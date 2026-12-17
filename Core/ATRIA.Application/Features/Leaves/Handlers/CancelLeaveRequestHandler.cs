using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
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

// İptal. Kim neyi iptal edebilir?
//   Talep sahibi: bekleyen talep (geri çekme) | onaylı ama başlamamış izin (onaylayanlara bilgi gider)
//   İK:           onaylı ve başlamış izin (gerekçe zorunlu, çalışana bilgi gider)
// İptal edilen izin bakiyeden kendiliğinden düşer: bakiye sadece bekleyen ve onaylı talepleri sayar.
public class CancelLeaveRequestHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    LeaveApproverResolver approverResolver,
    LeaveHistoryFactory historyFactory,
    PresenceService presenceService,
    LeaveNotificationService notifications,
    IUnitOfWork unitOfWork,
        IAuditLog auditLog,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CancelLeaveRequestCommand, BaseResult<LeaveRequestResult>>
{
    public async Task<BaseResult<LeaveRequestResult>> Handle(CancelLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        LeaveRequest? leave = await leaveRepository.GetByIdAsync(request.LeaveRequestId);
        AppUser? owner = leave is null ? null : await userManager.FindByIdAsync(leave.UserId.ToString());

        if (leave is null || owner is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        // ---------- 1) BU KİŞİ BU TALEBİ İPTAL EDEBİLİR Mİ? ----------
        BaseResult<LeaveRequestResult>? refusal = leave.UserId == userId
            ? CheckOwnerCancel(leave)
            : await CheckHumanResourcesCancelAsync(leave, owner, userId, request.Reason);

        if (refusal is not null)
        {
            return refusal;
        }

        // ---------- 2) İPTAL ----------
        LeaveStatus previousStatus = leave.Status;   // Bildirim "iptalden önce talep neredeydi?" diye sorar
        string? reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        LeaveRequestHistory cancellation = await historyFactory.CreateAsync(leave, LeaveAction.Cancelled, userId, reason);

        leave.Status = LeaveStatus.Cancelled;
        historyRepository.Add(cancellation);

        // İşlem kaydı: sadece İK'nın başlamış izni iptali (kişinin kendi geri çekmesi ve iptali izin geçmişinde var)
        if (leave.UserId != userId)
        {
            await auditLog.AddAsync(LeaveAuditEntries.Create(
                AuditEvents.LeaveCancelled,
                owner,
                leave,
                "Başlamış izin iptal edildi",
                [new AuditLogDetail { Label = "Gerekçe", Value = reason ?? string.Empty }]), cancellationToken);
        }

        // Aynı anda biri onay verdiyse xmin tutmaz → 409 (GlobalExceptionHandler)
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // ---------- 3) BİLDİRİM ----------
        await notifications.NotifyCancelledAsync(leave, owner, cancellation, previousStatus);

        // Başlamış onaylı izin iptal edildiyse kişi ofiste hemen İzinli'den çıksın
        if (previousStatus == LeaveStatus.Approved)
        {
            await presenceService.BroadcastLeaveOwnerAsync(leave, null, cancellationToken);
        }


        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }

    // Talep sahibi: bekleyen talebi her zaman, onaylı izni sadece başlamadan iptal eder.
    // null dönerse iptal serbest.
    private static BaseResult<LeaveRequestResult>? CheckOwnerCancel(LeaveRequest leave)
    {
        if (LeaveRules.IsPending(leave.Status))
        {
            return null;
        }

        if (leave.Status == LeaveStatus.Approved)
        {
            if (leave.StartDate > LeaveRules.TodayInTurkey())
            {
                return null;
            }

            return BaseResult<LeaveRequestResult>.Forbidden("Başlamış bir izni sadece İK kısaltabilir ya da iptal edebilir.");
        }

        return BaseResult<LeaveRequestResult>.Conflict($"Bu talep iptal edilemez. Talebin durumu: {DisplayNames.ForLeaveStatus(leave.Status)}.");
    }

    // İK: sadece onaylı ve başlamış izni, gerekçeyle iptal eder.
    private async Task<BaseResult<LeaveRequestResult>?> CheckHumanResourcesCancelAsync(LeaveRequest leave, AppUser owner, Guid userId, string? reason)
    {
        // İK değilse (ya da kendi talebiyse) talep yokmuş gibi: varlığı sızmasın
        if (!await approverResolver.IsHumanResourcesApproverAsync(leave.CompanyId, owner.Id, userId))
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        if (LeaveRules.IsPending(leave.Status))
        {
            return BaseResult<LeaveRequestResult>.Conflict("Bekleyen talebi sadece talep sahibi geri çekebilir. Uygun değilse talebi reddedin.");
        }

        if (leave.Status != LeaveStatus.Approved)
        {
            return BaseResult<LeaveRequestResult>.Conflict($"Bu talep iptal edilemez. Talebin durumu: {DisplayNames.ForLeaveStatus(leave.Status)}.");
        }

        if (leave.StartDate > LeaveRules.TodayInTurkey())
        {
            return BaseResult<LeaveRequestResult>.Forbidden("Başlamamış bir izni sadece talep sahibi iptal edebilir.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return BaseResult<LeaveRequestResult>.Fail("Reason", "İptal gerekçesi zorunludur.", ErrorType.Validation);
        }

        return null;
    }
}