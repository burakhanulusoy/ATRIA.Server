using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Handlers;

// İşlem kaydı ekranının üst kısmı: kartlar (önceki eşit dönemle), günlük grafik, kategori dağılımı, işlem yapanlar
// ve uyarı bandı (son 24 saatteki Kritik olaylar, dönemden bağımsız). Hesaplar AuditLogSummaryCalculator'da.
public class GetAuditLogSummaryHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IAuditLogReadService auditLogReadService,
    IReportReadService reportReadService) : IRequestHandler<GetAuditLogSummaryQuery, BaseResult<AuditLogSummaryResult>>
{
    private const int AlertLimit = 3;
    private static readonly TimeSpan AlertWindow = TimeSpan.FromHours(24);

    public async Task<BaseResult<AuditLogSummaryResult>> Handle(GetAuditLogSummaryQuery request, CancellationToken cancellationToken)
    {
        if (!AuditLogAccess.CanView(currentUser))
        {
            return BaseResult<AuditLogSummaryResult>.Forbidden(AuditLogAccess.ForbiddenMessage);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<AuditLogSummaryResult>.NotFound("Şirket bulunamadı.");
        }

        var (from, to) = AuditLogPeriod.Resolve(request.From, request.To, AppTimeZone.TodayInTurkey());
        var (previousFrom, previousTo) = AuditLogPeriod.Previous(from, to);
        var (fromUtc, toUtc) = AuditLogPeriod.ToUtcRange(from, to);
        var (previousFromUtc, previousToUtc) = AuditLogPeriod.ToUtcRange(previousFrom, previousTo);

        List<AuditLogStatRow> rows = await auditLogReadService.GetStatRowsAsync(fromUtc, toUtc, null, cancellationToken);
        List<AuditLogStatRow> previousRows = await auditLogReadService.GetStatRowsAsync(previousFromUtc, previousToUtc, null, cancellationToken);

        string loginCode = AuditEvents.LoginSucceeded.Code;
        int loginCount = await auditLogReadService.CountEventAsync(loginCode, fromUtc, toUtc, cancellationToken);
        int previousLoginCount = await auditLogReadService.CountEventAsync(loginCode, previousFromUtc, previousToUtc, cancellationToken);

        // Hafta sonu ve tam gün tatil gri zeminde (raporlarla aynı kural; arife çalışma günü)
        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(company.Id, from, to, cancellationToken);

        List<AuditLog> criticalLogs = await auditLogReadService.GetLatestBySeverityAsync(
            AuditSeverity.Critical, DateTime.UtcNow - AlertWindow, AlertLimit, cancellationToken);

        AuditLogSummaryResult result = AuditLogSummaryCalculator.Build(
            from,
            to,
            previousFrom,
            previousTo,
            rows,
            previousRows,
            loginCount,
            previousLoginCount,
            date => ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date)).IsWorkDay,
            criticalLogs,
            currentUser.UserId);

        return BaseResult<AuditLogSummaryResult>.Success(result);
    }
}