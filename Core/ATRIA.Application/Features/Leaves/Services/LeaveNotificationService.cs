using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Services;

// İzin bildirimlerinin TEK yeri: kime, hangi e-posta, kime canlı sinyal.
// Handler'lar sadece "talep açıldı" ya da "karar verildi" der; ayrıntıyı bilmez.
//
// Kim ne alır?
//   Talep açıldı          → ilk onaylayıcı(lar): "Onayınızı bekleyen talep"
//   Yönetici onayladı     → İK onaylayıcıları: "Onayınızı bekleyen talep" | çalışan: "Yönetici onayından geçti"
//   İK onayladı           → çalışan: "İzniniz onaylanmıştır" | departman yöneticisi: "Ekibinizde kesinleşen izin"
//   Reddedildi (iki adım) → çalışan: "Talebiniz reddedildi" (reddedenin adı, rolü, gerekçe)
// Canlı sinyal: talep sahibi + kararı veren + yeni onaylayıcılar (+ İK onayında departman yöneticisi).
//
// ÖNEMLİ: Bildirim, kayıt veritabanına yazıldıktan SONRA çağrılır. Bildirimde bir hata olursa
// onay geri alınmaz; hata loga yazılır ve kullanıcıya "onaylandı" cevabı yine döner.
// E-postalar zaten kuyruğa gider; gönderimde hata olursa Hangfire tekrar dener.
public class LeaveNotificationService(
    LeaveApproverResolver approverResolver,
    IRepository<Company> companyRepository,
    IEmailQueue emailQueue,
    ILeaveNotifier leaveNotifier,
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
                    OnRejected(leave, owner, decision, companyName);
                    break;
            }

            await SignalAsync(leave, decision.Action, signalUserIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin kararı bildirimi gönderilemedi. Talep: {LeaveRequestId}", leave.Id);
        }
    }

    // ---------- Yönetici onayladı: talep İK'ya geçti ----------
    private async Task OnManagerApprovedAsync(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision, string companyName, HashSet<Guid> signalUserIds)
    {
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
        LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, decision);
        emailQueue.Enqueue(service => service.SendLeaveApprovedAsync(ownerEmail, CancellationToken.None));

        // Departman yöneticisi ekibinin takvimini bilsin (yöneticisi yoksa ya da talep sahibi yöneticinin kendisiyse gitmez)
        UserContactRow? manager = await approverResolver.GetDepartmentManagerAsync(owner);

        if (manager is not null)
        {
            LeaveEmail managerEmail = BuildEmail(leave, owner, manager, companyName, decision);
            emailQueue.Enqueue(service => service.SendTeamLeaveApprovedAsync(managerEmail, CancellationToken.None));
            signalUserIds.Add(manager.Id);
        }
    }

    // ---------- Reddedildi: sadece çalışana ----------
    private void OnRejected(LeaveRequest leave, AppUser owner, LeaveRequestHistory decision, string companyName)
    {
        LeaveEmail ownerEmail = BuildEmail(leave, owner, ToContact(owner), companyName, decision);
        emailQueue.Enqueue(service => service.SendLeaveRejectedAsync(ownerEmail, CancellationToken.None));
    }

    // ================= YARDIMCILAR =================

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