using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.Leaves.Handlers;

// İK bakiye düzeltmesi. Kurallar:
//   - Kim: İK (talep sahibi dışındaki; İK yoksa müdür). Kimse kendi bakiyesini düzeltemez.
//   - Eksi düzeltme bakiyeyi eksiye düşüremez.
//   - Kayıt değiştirilemez, silinemez; yanlışlık ters bir düzeltmeyle kapatılır.
//   - Düzeltmeyi yapanın o anki adı ve rolü saklanır; çalışana e-posta ve canlı sinyal gider.
public class AdjustLeaveBalanceHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveBalanceAdjustment> adjustmentRepository,
    LeaveApproverResolver approverResolver,
    LeaveBalanceService balanceService,
    LeaveHistoryFactory historyFactory,
    LeaveNotificationService notifications,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber,
    ICurrentUserService currentUser) : IRequestHandler<AdjustLeaveBalanceCommand, BaseResult<LeaveBalanceResult>>
{
    public async Task<BaseResult<LeaveBalanceResult>> Handle(AdjustLeaveBalanceCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        // ---------- 1) KİŞİ: bu şirketin mi? (AppUser'da şirket filtresi yok, elle kontrol) ----------
        AppUser? employee = await userManager.FindByIdAsync(request.UserId.ToString());
        if (employee is null || employee.CompanyId != companyId || employee.Status == AccountStatus.Draft)
        {
            return BaseResult<LeaveBalanceResult>.NotFound("Kişi bulunamadı.");
        }

        // ---------- 2) YETKİ: izin onayındaki İK kuralının aynısı ----------
        if (!await approverResolver.IsHumanResourcesApproverAsync(companyId, employee.Id, userId))
        {
            string message = employee.Id == userId
                ? "Kendi izin bakiyenizi düzeltemezsiniz. Başka bir İK ya da müdür düzeltir."
                : "İzin bakiyesini sadece İK düzeltebilir.";

            return BaseResult<LeaveBalanceResult>.Forbidden(message);
        }

        // Kontrol ve kayıt aynı kilidin içinde: aynı anda gelen iki düzeltme ya da kişinin o an açtığı izin talebi
        // bakiyeyi eksiye düşüremez (LeaveLocks). Bildirim kilidin dışında.
        (LeaveBalanceAdjustment? adjustment, BaseResult<LeaveBalanceResult>? error) = await unitOfWork.ExecuteExclusivelyAsync(
            LeaveLocks.ForBalanceOf(employee.Id), () => CheckAndSaveAsync(request, employee, companyId, userId, cancellationToken), cancellationToken);

        if (adjustment is null)
        {
            return error!;
        }

        // GÜNCEL BAKİYE + BİLDİRİM
        LeaveBalanceResult balance = await balanceService.GetAsync(employee.Id, companyId, request.Year);
        await notifications.NotifyBalanceAdjustedAsync(employee, adjustment, balance);

        return BaseResult<LeaveBalanceResult>.Success(balance);
    }

    // Düzeltilebiliyorsa kaydeder ve Adjustment döner; düzeltilemiyorsa Error doludur
    private async Task<(LeaveBalanceAdjustment? Adjustment, BaseResult<LeaveBalanceResult>? Error)> CheckAndSaveAsync(
        AdjustLeaveBalanceCommand request, AppUser employee, Guid companyId, Guid userId, CancellationToken cancellationToken)
    {
        // ---------- 3) EKSİ DÜZELTME: bakiye eksiye düşemez ----------
        // Geçmiş bir yıl eksiltilirse fark devirle sonraki yıllara da geçer; bu yüzden düzeltilen yıldan
        // bu yıla kadar HER yıl kontrol edilir (en fazla 3 yıl).
        if (request.Days < 0)
        {
            int lastYear = Math.Max(request.Year, LeaveRules.TodayInTurkey().Year);

            for (int year = request.Year; year <= lastYear; year++)
            {
                LeaveBalanceResult yearBalance = await balanceService.GetAsync(employee.Id, companyId, year);

                if (yearBalance.Available + request.Days < 0)
                {
                    return (null, BaseResult<LeaveBalanceResult>.Fail("Days",
                        $"Bakiye eksiye düşemez. {year} yılında kullanılabilir bakiye {LeaveFormatter.FormatDays(yearBalance.Available)}.",
                        ErrorType.Validation));
                }
            }
        }

        // ---------- 4) KAYDET ----------
        LeaveActor actor = await historyFactory.GetActorAsync(userId);

        var adjustment = new LeaveBalanceAdjustment
        {
            CompanyId = companyId,
            UserId = employee.Id,
            Year = request.Year,
            Days = request.Days,
            Reason = request.Reason.Trim(),
            AdjustedById = userId,
            AdjustedByName = actor.Name,
            AdjustedByRole = actor.Role
        };

        adjustmentRepository.Add(adjustment);

        // İşlem kaydı: düzeltmeyle aynı SaveChanges'te yazılır. Özet: "+2 gün (2026)"
        string daysText = FormatSignedDays(adjustment.Days);
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.LeaveBalanceAdjusted,
            TargetType = AuditTargetType.Person,
            TargetId = employee.Id,
            TargetName = employee.FullName,
            TargetDetail = await personDescriber.DescribeAsync(employee),
            Summary = $"{daysText} ({adjustment.Year})",
            Details =
            [
                new AuditLogDetail { Label = "Yıl", Value = adjustment.Year.ToString(CultureInfo.InvariantCulture) },
                new AuditLogDetail { Label = "Gün", Value = daysText },
                new AuditLogDetail { Label = "Gerekçe", Value = adjustment.Reason }
            ]
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (adjustment, null);
    }

    // "+2 gün", "-0,5 gün" (Türkçe ondalık virgül)
    private static string FormatSignedDays(decimal days)
    {
        string sign = days > 0 ? "+" : string.Empty;
        return $"{sign}{days.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR"))} gün";
    }
}