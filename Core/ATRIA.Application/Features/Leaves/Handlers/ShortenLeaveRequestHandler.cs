using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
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

// Kısaltma: İK, başlamış bir iznin bitiş tarihini öne çeker (örneğin çalışan iki gün erken döndü).
// Gün sayısı yeni tarihlerle yeniden hesaplanır; aradaki fark bakiyeye kendiliğinden geri döner.
public class ShortenLeaveRequestHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    IRepository<CompanyHoliday> holidayRepository,
    PresenceService presenceService,
    LeaveApproverResolver approverResolver,
    LeaveHistoryFactory historyFactory,
    LeaveNotificationService notifications,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<ShortenLeaveRequestCommand, BaseResult<LeaveRequestResult>>
{
    public async Task<BaseResult<LeaveRequestResult>> Handle(ShortenLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        LeaveRequest? leave = await leaveRepository.GetByIdAsync(request.LeaveRequestId);
        AppUser? owner = leave is null ? null : await userManager.FindByIdAsync(leave.UserId.ToString());

        // Sadece İK (talep sahibi dışındaki; İK yoksa müdür). Diğerlerine talep yokmuş gibi görünür.
        if (leave is null || owner is null
            || !await approverResolver.IsHumanResourcesApproverAsync(leave.CompanyId, owner.Id, userId))
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        // ---------- 1) KURALLAR ----------
        if (leave.Status != LeaveStatus.Approved)
        {
            return BaseResult<LeaveRequestResult>.Conflict("Sadece onaylanmış izin kısaltılabilir.");
        }

        if (leave.StartDate > LeaveRules.TodayInTurkey())
        {
            return BaseResult<LeaveRequestResult>.Conflict("Başlamamış izin kısaltılamaz. Çalışan izni iptal edip yeni talep açabilir.");
        }

        // Yeni bitiş: başlangıçla eski bitiş arasında (eski bitiş dahil değil, yoksa kısaltma olmaz)
        if (request.NewEndDate < leave.StartDate || request.NewEndDate >= leave.EndDate)
        {
            return BaseResult<LeaveRequestResult>.Fail("NewEndDate", "Yeni bitiş tarihi, izin başlangıcı ile mevcut bitiş tarihi arasında olmalı.", ErrorType.Validation);
        }

        // ---------- 2) YENİ GÜN SAYISI (hafta sonu ve tatiller hariç; çok günlük izinde yarım gün yok) ----------
        var holidays = await holidayRepository.GetWhereAsync(h => h.Date >= leave.StartDate && h.Date <= request.NewEndDate);
        decimal newDays = LeaveDayCalculator.Calculate(leave.StartDate, request.NewEndDate, null, holidays.ToDictionary(h => h.Date));

        if (newDays == 0)
        {
            return BaseResult<LeaveRequestResult>.Fail("NewEndDate", "Yeni tarihlerde iş günü kalmıyor. İzni kısaltmak yerine iptal edin.", ErrorType.Validation);
        }

        // ---------- 3) KAYDET ----------
        // Geçmişe eski ve yeni tarih de yazılır: kayıt tek başına okunduğunda neyin değiştiği anlaşılsın
        string oldDates = LeaveFormatter.FormatDates(leave.StartDate, leave.EndDate, null);
        string newDates = LeaveFormatter.FormatDates(leave.StartDate, request.NewEndDate, null);
        string note = $"{oldDates} ({LeaveFormatter.FormatDays(leave.Days)}) yerine {newDates} ({LeaveFormatter.FormatDays(newDays)}). Gerekçe: {request.Reason!.Trim()}";

        LeaveRequestHistory shortening = await historyFactory.CreateAsync(leave, LeaveAction.Shortened, userId, note);

        DateOnly previousEndDate = leave.EndDate;   // Durum yayını için: izin bugünü kapsıyor muydu?


        // İşlem kaydı için önce / sonra: "Bitiş: 20 Aralık 2026 → 18 Aralık 2026", "Gün: 5 iş günü → 3 iş günü"
        var changes = new AuditChangeList();
        changes.Track("Bitiş", AuditValueFormat.Date(leave.EndDate), AuditValueFormat.Date(request.NewEndDate));
        changes.Track("Gün", LeaveFormatter.FormatDays(leave.Days), LeaveFormatter.FormatDays(newDays));

        leave.EndDate = request.NewEndDate;
        leave.Days = newDays;
        historyRepository.Add(shortening);


        // Kayıt kısaltmayla aynı SaveChanges'te yazılır
        await auditLog.AddAsync(LeaveAuditEntries.Create(
            AuditEvents.LeaveShortened,
            owner,
            leave,
            changes.BuildSummary(),
            [new AuditLogDetail { Label = "Gerekçe", Value = request.Reason!.Trim() }],
            changes.Items), cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // ---------- 4) BİLDİRİM ----------
        await notifications.NotifyShortenedAsync(leave, owner, shortening);


        // Bugün izinliydi ve izin artık bugünden önce bitiyorsa kişi ofiste hemen İzinli'den çıksın
        await presenceService.BroadcastLeaveOwnerAsync(leave, previousEndDate, cancellationToken);

        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }
}