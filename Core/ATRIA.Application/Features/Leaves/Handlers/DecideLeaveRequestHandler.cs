using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

// Onay ya da ret. Akış:
//   1) Talebi ve sahibini bul
//   2) Bu kişi talebin ŞU ANKİ adımında karar verebilir mi? (LeaveApproverResolver)
//      Veremiyorsa doğru cevabı seç: 403, 404 ya da 409
//   3) Yeni durumu hesapla, geçmişe satır ekle, kaydet
//   4) Bildirimleri gönder (e-posta kuyruğu + canlı sinyal)
public class DecideLeaveRequestHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    LeaveApproverResolver approverResolver,
    PresenceService presenceService,
    LeaveHistoryFactory historyFactory,
    LeaveNotificationService notifications,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<DecideLeaveRequestCommand, BaseResult<LeaveRequestResult>>
{
    // Geçmişteki "karar" olayları (onay ya da ret). Çift tıklamayı yakalamak için kullanılır.
    private static readonly LeaveAction[] DecisionActions =
    [
        LeaveAction.ManagerApproved,
        LeaveAction.ManagerRejected,
        LeaveAction.HumanResourcesApproved,
        LeaveAction.HumanResourcesRejected
    ];

    public async Task<BaseResult<LeaveRequestResult>> Handle(DecideLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        // ---------- 1) TALEP VE SAHİBİ ----------
        // Takip edilir (tracked): durumu değiştirip kaydedeceğiz. Şirket filtresi otomatik.
        LeaveRequest? leave = await leaveRepository.GetByIdAsync(request.LeaveRequestId);
        if (leave is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        AppUser? owner = await userManager.FindByIdAsync(leave.UserId.ToString());
        if (owner is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        // ---------- 2) YETKİ ----------
        IReadOnlyList<UserContactRow> approvers = await approverResolver.GetCurrentApproversAsync(leave, owner);

        if (!approvers.Any(a => a.Id == userId))
        {
            return await RefuseAsync(leave, owner, userId);
        }

        // ---------- 3) KARAR ----------
        // (YENİ) Yönetici adımında departmanın aktif yöneticisi yoksa kararı İK verir (resolver bunu sağladı).
        // İK'nın kararı iki adımın yerine geçer: İK adımındaymış gibi işlenir, onayda izin doğrudan kesinleşir.
        bool humanResourcesDecidesManagerStep = leave.Status == LeaveStatus.PendingManager
            && await approverResolver.GetDepartmentManagerAsync(owner) is null;

        LeaveStatus step = humanResourcesDecidesManagerStep ? LeaveStatus.PendingHumanResources : leave.Status;

        (LeaveAction action, LeaveStatus newStatus) = GetTransition(step, request.Approve);
        string? note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        LeaveRequestHistory decision = await historyFactory.CreateAsync(leave, action, userId, note);

        leave.Status = newStatus;
        historyRepository.Add(decision);


        // İşlem kaydı: kararla aynı SaveChanges'te yazılır (iki kişi aynı anda karar verirse ikisi de geri alınır)
        await auditLog.AddAsync(LeaveAuditEntries.Create(
            request.Approve ? AuditEvents.LeaveApproved : AuditEvents.LeaveRejected,
            owner,
            leave,
            DescribeStep(action, humanResourcesDecidesManagerStep),
            BuildNoteDetails(note)), cancellationToken);

        // Başka biri aynı anda karar verdiyse burada DbUpdateConcurrencyException fırlar (xmin kontrolü,
        // LeaveRequestConfiguration'a bak). GlobalExceptionHandler bunu 409'a çevirir; ikinci karar kaydedilmez.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // ---------- 4) BİLDİRİM ----------
        await notifications.NotifyDecisionAsync(leave, owner, decision);


        // İzin kesinleşti ve bugünü kapsıyorsa (örneğin geçmişe dönük hastalık izni) kişi ofiste hemen İzinli görünsün
        if (leave.Status == LeaveStatus.Approved)
        {
            await presenceService.BroadcastLeaveOwnerAsync(leave, null, cancellationToken);
        }

        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }

    // Talep hangi adımdaysa karar onu nereye götürür?
    //   Yönetici adımı: onay → İK adımı, ret → Reddedildi
    //   İK adımı:       onay → Onaylandı (izin kesinleşir), ret → Reddedildi
    // Bu metoda sadece onay bekleyen talepler gelir (resolver beklemeyen talepte boş liste döner).
    private static (LeaveAction Action, LeaveStatus Status) GetTransition(LeaveStatus current, bool approve)
    {
        if (current == LeaveStatus.PendingManager)
        {
            if (approve)
            {
                return (LeaveAction.ManagerApproved, LeaveStatus.PendingHumanResources);
            }

            return (LeaveAction.ManagerRejected, LeaveStatus.Rejected);
        }

        if (approve)
        {
            return (LeaveAction.HumanResourcesApproved, LeaveStatus.Approved);
        }

        return (LeaveAction.HumanResourcesRejected, LeaveStatus.Rejected);
    }

    // Kayıttaki adım: "Yönetici onayı, İK onayı bekleniyor", "İK onayı, izin kesinleşti"...
    private static string DescribeStep(LeaveAction action, bool humanResourcesDecidesManagerStep)
    {
        if (action == LeaveAction.ManagerApproved)
        {
            return "Yönetici onayı, İK onayı bekleniyor";
        }

        if (action == LeaveAction.ManagerRejected)
        {
            return "Yönetici reddi";
        }

        string noManager = humanResourcesDecidesManagerStep ? " (departmanın yöneticisi yok)" : string.Empty;
        if (action == LeaveAction.HumanResourcesApproved)
        {
            return $"İK onayı{noManager}, izin kesinleşti";
        }

        return $"İK reddi{noManager}";
    }

    // Karar notu (retteki gerekçe ya da onaydaki not) varsa ayrıntıda
    private static List<AuditLogDetail> BuildNoteDetails(string? note)
    {
        var details = new List<AuditLogDetail>();
        if (note is not null)
        {
            details.Add(new AuditLogDetail { Label = "Not", Value = note });
        }

        return details;
    }

    // Kişi bu talebe şu an karar veremiyor. Hangi cevap doğru?
    //   403: kendi talebi | talep onay bekliyor ama başka birinin adımında
    //   404: bu taleple hiç ilgisi yok (varlığı da sızmasın)
    //   409: talep ARTIK onun adımında değil (az önce kendisi karar verdi ya da talep sonuçlandı)
    private async Task<BaseResult<LeaveRequestResult>> RefuseAsync(LeaveRequest leave, AppUser owner, Guid userId)
    {
        if (owner.Id == userId)
        {
            return BaseResult<LeaveRequestResult>.Forbidden("Kendi izin talebinize karar veremezsiniz.");
        }

        // Bu talebe daha önce karar verdi mi? (çift tıklama, eski sekmeden ikinci kez onay)
        bool decidedBefore = await historyRepository.AnyAsync(h =>
            h.LeaveRequestId == leave.Id && h.ActorId == userId && DecisionActions.Contains(h.Action));

        // Bu taleple ilgisi olan biri mi? İK ve müdür bütün talepleri görür; departman yöneticisi kendi ekibininkini.
        bool isInvolved = decidedBefore
            || currentUser.IsInRole(RoleNames.HumanResources)
            || currentUser.IsInRole(RoleNames.Manager)
            || await IsDepartmentManagerOfAsync(owner, userId);

        if (!isInvolved)
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        string status = DisplayNames.ForLeaveStatus(leave.Status);

        if (decidedBefore || !LeaveRules.IsPending(leave.Status))
        {
            return BaseResult<LeaveRequestResult>.Conflict($"Bu talep artık sizin onayınızı beklemiyor. Talebin durumu: {status}.");
        }

        return BaseResult<LeaveRequestResult>.Forbidden($"Bu talep şu an sizin onayınızı beklemiyor. Talebin durumu: {status}.");
    }

    private async Task<bool> IsDepartmentManagerOfAsync(AppUser owner, Guid userId)
    {
        UserContactRow? manager = await approverResolver.GetDepartmentManagerAsync(owner);
        return manager?.Id == userId;
    }
}