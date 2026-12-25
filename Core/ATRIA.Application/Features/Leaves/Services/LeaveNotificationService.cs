using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Services;

// İzin bildirimlerinin TEK yeri: kime hangi e-posta, kimin ziline ne, kime canlı sinyal.
// Handler'lar sadece "talep açıldı" ya da "karar verildi" der; ayrıntıyı bilmez.
//
// Kim ne alır?
//   Talep açıldı          → ilk onaylayıcı(lar): "Onayınızı bekleyen talep"
//   Yönetici onayladı     → İK onaylayıcıları: "Onayınızı bekleyen talep" | çalışan: "Yönetici onayından geçti"
//   İK onayladı           → çalışan: "İzniniz onaylanmıştır" | departman yöneticisi: "Ekibinizde kesinleşen izin"
//   Reddedildi (iki adım) → çalışan: "Talebiniz reddedildi" (reddedenin adı, rolü, gerekçe)
//   Zil: metinler LeaveNotificationTexts'te. Onay bekleyenler tek satırda birleşir (WaitingApprovalsNotifier).
// Canlı sinyal: talep sahibi + kararı veren + yeni onaylayıcılar (+ İK onayında departman yöneticisi).
//
// ÖNEMLİ: Bildirim, kayıt veritabanına yazıldıktan SONRA çağrılır. Bildirimde bir hata olursa
// onay geri alınmaz; hata loga yazılır ve kullanıcıya "onaylandı" cevabı yine döner.
// E-postalar zaten kuyruğa gider; gönderimde hata olursa Hangfire tekrar dener.
public class LeaveNotificationService(
    LeaveApproverResolver approverResolver,
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    IEmailQueue emailQueue,
    ILeaveNotifier leaveNotifier,
    NotificationSender notifications,
    WaitingApprovalsNotifier waitingApprovals,
    ILogger<LeaveNotificationService> logger)
{
    // ================= TALEP AÇILDI =================
    public async Task NotifySubmittedAsync(LeaveRequest leave, AppUser owner)
    {
        try
        {
            string companyName = await GetCompanyNameAsync(leave.CompanyId);
            IReadOnlyList<UserContactRow> approvers = await approverResolver.GetCurrentApproversAsync(leave, owner);

            foreach (UserContactRow approver in approvers)
            {
                LeaveEmail email = BuildEmail(leave, owner, approver, companyName, decision: null);
                emailQueue.Enqueue(service => service.SendLeaveApprovalRequestedAsync(email, CancellationToken.None));
            }

            await SignalAsync(leave, LeaveAction.Submitted, [owner.Id, .. approvers.Select(a => a.Id)]);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin talebi bildirimi gönderilemedi. Talep: {LeaveRequestId}", leave.Id);
        }

        await waitingApprovals.RefreshAsync(leave.CompanyId);
    }

    // ================= KARAR VERİLDİ (onay ya da ret) =================
    // decision: az önce yazılan geçmiş satırı. Kararı verenin adı, rolü ve notu buradan okunur.
    public async Task NotifyDecisionAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision)
    {
        try
        {
            string companyName = await GetCompanyNameAsync(leave.CompanyId);

            // Canlı sinyalin alıcıları. HashSet: aynı kişi iki kez eklenirse tek sayılır.
            var signalUserIds = new HashSet<Guid> { owner.Id, decision.ActorId };

            switch (decision.Action)
            {
                case LeaveAction.ManagerApproved:
                    await OnManagerApprovedAsync(leave, owner, decision, companyName, signalUserIds);
                    break;

                case LeaveAction.HumanResourcesApproved:
                    await OnHumanResourcesApprovedAsync(leave, owner, decision, companyName, signalUserIds);
                    break;

                case LeaveAction.ManagerRejected:
                case LeaveAction.HumanResourcesRejected:
                    await OnRejectedAsync(leave, owner, decision, companyName);
                    break;
            }

            await SignalAsync(leave, decision.Action, signalUserIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin kararı bildirimi gönderilemedi. Talep: {LeaveRequestId}", leave.Id);
        }

        await waitingApprovals.RefreshAsync(leave.CompanyId);
    }

    // ================= İPTAL =================
    // previousStatus: talep iptalden ÖNCE hangi durumdaydı (şimdiki durumu artık Cancelled)
    public async Task NotifyCancelledAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory cancellation, LeaveStatus previousStatus)
    {
        try
        {
            string companyName = await GetCompanyNameAsync(leave.CompanyId);
            var signalUserIds = new HashSet<Guid> { owner.Id, cancellation.ActorId };

            if (LeaveRules.IsPending(previousStatus))
            {
                // Çalışan bekleyen talebini geri çekti: e-posta yok, onay bekleyen kişinin listesi canlı yenilensin
                IReadOnlyList<UserContactRow> approvers = await approverResolver.GetApproversAsync(leave, owner, previousStatus);
                signalUserIds.UnionWith(approvers.Select(a => a.Id));
            }
            else if (cancellation.ActorId == owner.Id)
            {
                // Çalışan onaylı (başlamamış) iznini iptal etti: onaylayanlara bilgi
                foreach (UserContactRow approver in await GetPreviousApproversAsync(leave))
                {
                    await notifications.SendAsync(leave.CompanyId, approver.Id, NotificationKind.ApprovedLeaveCancelled,
                        LeaveNotificationTexts.ApprovedLeaveCancelled(leave, owner.FullName), leave.Id);

                    LeaveEmail email = BuildEmail(leave, owner, approver, companyName, cancellation);
                    emailQueue.Enqueue(service => service.SendLeaveCancelledToApproversAsync(email, CancellationToken.None));
                    signalUserIds.Add(approver.Id);
                }
            }
            else
            {
                // İK başlamış izni iptal etti: çalışana bilgi, departman yöneticisinin takvimi yenilensin
                await NotifyOwnerAsync(leave, NotificationKind.LeaveCancelled, LeaveNotificationTexts.Cancelled(leave, cancellation.ActorName));

                LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, cancellation);
                emailQueue.Enqueue(service => service.SendLeaveCancelledByHumanResourcesAsync(ownerEmail, CancellationToken.None));
                await AddDepartmentManagerAsync(owner, signalUserIds);
            }

            await SignalAsync(leave, LeaveAction.Cancelled, signalUserIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin iptal bildirimi gönderilemedi. Talep: {LeaveRequestId}", leave.Id);
        }

        await waitingApprovals.RefreshAsync(leave.CompanyId);
    }

    // ================= HESAP KAPANDI =================
    // Kişinin izinleri hesabıyla birlikte iptal oldu: e-posta yok, onaylayanların listesi ve takvimi canlı yenilensin
    public async Task NotifyAccountClosedAsync(AppUser owner, IReadOnlyList<LeaveRequest> cancelledLeaves)
    {
        // Kapanan hesap onaylayansa bekleyen talepler başkasına geçti: izni iptal olmasa da ziller yenilenir
        await waitingApprovals.RefreshAsync(owner.CompanyId!.Value);

        if (cancelledLeaves.Count == 0)
        {
            return;
        }

        try
        {
            LeaveApproverDirectory directory = await approverResolver.LoadAsync(cancelledLeaves[0].CompanyId);
            List<Guid> approverIds = directory.GetApprovers(LeaveStatus.PendingManager, owner.Id, owner.DepartmentId)
                .Concat(directory.GetApprovers(LeaveStatus.PendingHumanResources, owner.Id, owner.DepartmentId))
                .Select(approver => approver.Id)
                .ToList();

            foreach (LeaveRequest leave in cancelledLeaves)
            {
                await SignalAsync(leave, LeaveAction.Cancelled, approverIds);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Hesabı kapanan kişinin izin sinyali gönderilemedi. Kişi: {UserId}", owner.Id);
        }
    }

    // ================= KISALTMA =================
    public async Task NotifyShortenedAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory shortening)
    {
        try
        {
            await NotifyOwnerAsync(leave, NotificationKind.LeaveShortened, LeaveNotificationTexts.Shortened(leave));

            string companyName = await GetCompanyNameAsync(leave.CompanyId);

            // E-postadaki tarihler leave'den gelir: artık yeni (kısaltılmış) tarihler
            LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, shortening);
            emailQueue.Enqueue(service => service.SendLeaveShortenedAsync(ownerEmail, CancellationToken.None));

            var signalUserIds = new HashSet<Guid> { owner.Id, shortening.ActorId };
            await AddDepartmentManagerAsync(owner, signalUserIds);

            await SignalAsync(leave, LeaveAction.Shortened, signalUserIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin kısaltma bildirimi gönderilemedi. Talep: {LeaveRequestId}", leave.Id);
        }
    }

    // ================= BAKİYE DÜZELTMESİ =================
    // balance: düzeltmeden SONRAKİ bakiye (e-postada "Güncel kalan")
    public async Task NotifyBalanceAdjustedAsync(AppUser employee, LeaveBalanceAdjustment adjustment, LeaveBalanceResult balance)
    {
        try
        {
            await notifications.SendAsync(adjustment.CompanyId, employee.Id, NotificationKind.LeaveBalanceAdjusted,
                LeaveNotificationTexts.BalanceAdjusted(adjustment, balance.Remaining));

            string companyName = await GetCompanyNameAsync(adjustment.CompanyId);
            string sign = adjustment.Days > 0 ? "+" : string.Empty;   // Eksi işaret sayının kendisinde zaten var

            var email = new LeaveBalanceEmail(
                ToEmail: employee.Email ?? string.Empty,
                ToName: employee.FullName,
                CompanyName: companyName,
                YearText: adjustment.Year.ToString(),
                ChangeText: sign + LeaveFormatter.FormatDays(adjustment.Days),
                ResultText: LeaveFormatter.FormatDays(balance.Remaining),
                ActorName: adjustment.AdjustedByName,
                ActorRole: DisplayNames.ForRole(adjustment.AdjustedByRole),
                Reason: adjustment.Reason);

            emailQueue.Enqueue(service => service.SendLeaveBalanceAdjustedAsync(email, CancellationToken.None));
            await leaveNotifier.LeaveBalanceChangedAsync(employee.Id, new LeaveBalanceChangedMessage(employee.Id, adjustment.Year));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Bakiye düzeltmesi bildirimi gönderilemedi. Kişi: {UserId}", employee.Id);
        }
    }

    // ================= YILLIK HAK DEĞİŞİKLİĞİ =================
    public async Task NotifyEntitlementChangedAsync(AppUser employee, LeaveEntitlementChange change)
    {
        try
        {
            await notifications.SendAsync(change.CompanyId, employee.Id, NotificationKind.LeaveEntitlementChanged,
                LeaveNotificationTexts.EntitlementChanged(change));

            string companyName = await GetCompanyNameAsync(change.CompanyId);

            var email = new LeaveBalanceEmail(
                ToEmail: employee.Email ?? string.Empty,
                ToName: employee.FullName,
                CompanyName: companyName,
                YearText: $"{change.EffectiveYear} yılından itibaren",
                ChangeText: $"{change.OldDays} → {change.NewDays} iş günü",
                ResultText: $"{change.NewDays} iş günü",
                ActorName: change.ChangedByName,
                ActorRole: DisplayNames.ForRole(change.ChangedByRole),
                Reason: change.Reason);

            emailQueue.Enqueue(service => service.SendLeaveEntitlementChangedAsync(email, CancellationToken.None));
            await leaveNotifier.LeaveBalanceChangedAsync(employee.Id, new LeaveBalanceChangedMessage(employee.Id, change.EffectiveYear));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Yıllık hak değişikliği bildirimi gönderilemedi. Kişi: {UserId}", employee.Id);
        }
    }

    // ---------- Yönetici onayladı: talep İK'ya geçti ----------
    private async Task OnManagerApprovedAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision, string companyName, HashSet<Guid> signalUserIds)
    {
        await NotifyOwnerAsync(leave, NotificationKind.LeaveForwarded, LeaveNotificationTexts.Forwarded(leave));

        // Talebin durumu artık PendingHumanResources: resolver İK onaylayıcılarını verir
        IReadOnlyList<UserContactRow> approvers = await approverResolver.GetCurrentApproversAsync(leave, owner);

        foreach (UserContactRow approver in approvers)
        {
            LeaveEmail approverEmail = BuildEmail(leave, owner, approver, companyName, decision);
            emailQueue.Enqueue(service => service.SendLeaveApprovalRequestedAsync(approverEmail, CancellationToken.None));
            signalUserIds.Add(approver.Id);
        }

        LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, decision);
        emailQueue.Enqueue(service => service.SendLeaveForwardedToHumanResourcesAsync(ownerEmail, CancellationToken.None));
    }

    // ---------- İK onayladı: izin kesinleşti ----------
    private async Task OnHumanResourcesApprovedAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision, string companyName, HashSet<Guid> signalUserIds)
    {
        await NotifyOwnerAsync(leave, NotificationKind.LeaveApproved, LeaveNotificationTexts.Approved(leave));

        LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, decision);
        emailQueue.Enqueue(service => service.SendLeaveApprovedAsync(ownerEmail, CancellationToken.None));

        // Departman yöneticisi ekibinin takvimini bilsin (yöneticisi yoksa ya da talep sahibi yöneticinin kendisiyse gitmez)
        UserContactRow? manager = await approverResolver.GetDepartmentManagerAsync(owner);

        if (manager is not null)
        {
            // Kararı kendisi verdiyse zilinde tekrar söylenmez
            if (manager.Id != decision.ActorId)
            {
                await notifications.SendAsync(leave.CompanyId, manager.Id, NotificationKind.TeamLeaveApproved,
                    LeaveNotificationTexts.TeamLeaveApproved(leave, owner.FullName), leave.Id);
            }

            LeaveEmail managerEmail = BuildEmail(leave, owner, manager, companyName, decision);
            emailQueue.Enqueue(service => service.SendTeamLeaveApprovedAsync(managerEmail, CancellationToken.None));
            signalUserIds.Add(manager.Id);
        }
    }

    // ---------- Reddedildi: sadece çalışana ----------
    private async Task OnRejectedAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision, string companyName)
    {
        await NotifyOwnerAsync(leave, NotificationKind.LeaveRejected, LeaveNotificationTexts.Rejected(leave));

        LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, decision);
        emailQueue.Enqueue(service => service.SendLeaveRejectedAsync(ownerEmail, CancellationToken.None));
    }

    // ================= YARDIMCILAR =================

    // Talep sahibinin ziline: basınca talebin kendisi açılır
    private async Task NotifyOwnerAsync(LeaveRequest leave, NotificationKind kind, NotificationContent content)
    {
        await notifications.SendAsync(leave.CompanyId, leave.UserId, kind, content, leave.Id);
    }

    // Talebi daha önce onaylamış kişiler (geçmişteki onay satırlarından). Hesabı kapanmış olanlara gönderilmez.
    private async Task<List<UserContactRow>> GetPreviousApproversAsync(LeaveRequest leave)
    {
        var approvals = await historyRepository.GetWhereAsync(h =>
            h.LeaveRequestId == leave.Id
            && (h.Action == LeaveAction.ManagerApproved || h.Action == LeaveAction.HumanResourcesApproved));

        var contacts = new List<UserContactRow>();

        foreach (Guid actorId in approvals.Select(h => h.ActorId).Distinct())
        {
            AppUser? approver = await userManager.FindByIdAsync(actorId.ToString());

            if (approver is not null && approver.Status == AccountStatus.Active)
            {
                contacts.Add(ToContact(approver));
            }
        }

        return contacts;
    }

    // Departman yöneticisi varsa canlı sinyal alıcılarına ekler (ekibinin takvimi yenilensin)
    private async Task AddDepartmentManagerAsync(AppUser owner, HashSet<Guid> signalUserIds)
    {
        UserContactRow? manager = await approverResolver.GetDepartmentManagerAsync(owner);

        if (manager is not null)
        {
            signalUserIds.Add(manager.Id);
        }
    }

    // E-postanın bütün metinleri burada hazırlanır (şablon sadece yerleştirir)
    private static LeaveEmail BuildEmail(LeaveRequest leave, AppUser owner, UserContactRow recipient, string companyName, LeaveRequestHistory? decision)
    {
        return new LeaveEmail(
            ToEmail: recipient.Email,
            ToName: recipient.FullName,
            CompanyName: companyName,
            EmployeeName: owner.FullName,
            LeaveTypeName: DisplayNames.ForLeaveType(leave.Type),
            DateRange: LeaveFormatter.FormatDates(leave.StartDate, leave.EndDate, leave.HalfDay),
            DaysText: LeaveFormatter.FormatDays(leave.Days),
            Reason: leave.Reason,
            ActorName: decision?.ActorName,
            ActorRole: decision is null ? null : DisplayNames.ForRole(decision.ActorRole),
            Note: decision?.Note);
    }

    // Talep sahibini alıcı olarak yaz. Giriş yapabilen her hesabın e-postası var (hesap açılırken zorunlu).
    private static UserContactRow ToContact(AppUser user)
    {
        return new UserContactRow(user.Id, user.FullName, user.Email ?? string.Empty);
    }

    private async Task<string> GetCompanyNameAsync(Guid companyId)
    {
        Company? company = await companyRepository.GetByIdAsync(companyId);
        return company?.Name ?? string.Empty;
    }

    private async Task SignalAsync(LeaveRequest leave, LeaveAction action, IEnumerable<Guid> userIds)
    {
        var message = new LeaveRequestChangedMessage(leave.Id, leave.UserId, leave.Status, action);
        await leaveNotifier.LeaveRequestChangedAsync(userIds.Distinct().ToList(), message);
    }
}