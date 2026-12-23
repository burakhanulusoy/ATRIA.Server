using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Queries;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using MediatR;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Handlers;

public class GetAiCostsHandler(AiCostReportBuilder reportBuilder) : IRequestHandler<GetAiCostsQuery, BaseResult<AiCostsResult>>
{
    public async Task<BaseResult<AiCostsResult>> Handle(GetAiCostsQuery request, CancellationToken cancellationToken)
    {
        (AiCostsResult result, _) = await reportBuilder.BuildAsync(AiCostPeriod.Resolve(request.Month), cancellationToken);
        return BaseResult<AiCostsResult>.Success(result);
    }
}

// Tabloda şirkete tıklayınca açılan ayrıntı
public class GetAiCompanyCostHandler(CompanyAiAdmin admin, AiCostReportBuilder reportBuilder)
    : IRequestHandler<GetAiCompanyCostQuery, BaseResult<AiCompanyCostDetailResult>>
{
    public async Task<BaseResult<AiCompanyCostDetailResult>> Handle(GetAiCompanyCostQuery request, CancellationToken cancellationToken)
    {
        BaseResult<CompanyAiDetailResult> company = await admin.GetDetailAsync(request.CompanyId, cancellationToken);
        if (!company.IsSuccessful)
        {
            return BaseResult<AiCompanyCostDetailResult>.NotFound(company.Errors.First().ErrorMessage);
        }

        AiCostPeriod period = AiCostPeriod.Resolve(request.Month);
        IReadOnlyList<AiCostRow> rows = await reportBuilder.ReadCompanyAsync(request.CompanyId, period, cancellationToken);

        return BaseResult<AiCompanyCostDetailResult>.Success(new AiCompanyCostDetailResult(
            period.Month,
            company.Data!,
            rows.Sum(r => r.CostUsd),
            rows.Sum(r => r.RequestCount),
            AiCostReportBuilder.FillDays(rows, period),
            AiCostReportBuilder.ShareByJob(rows)));
    }
}

// Excel: sayfadaki rakamların aynısı. Kişisel bilgi ve soru/cevap yok.
public class ExportAiCostsHandler(AiCostReportBuilder reportBuilder, IAiCostExcelExporter excelExporter)
    : IRequestHandler<ExportAiCostsQuery, BaseResult<ExportFileResult>>
{
    private const string OwnTestsName = "Panel denemeleri";
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<ExportFileResult>> Handle(ExportAiCostsQuery request, CancellationToken cancellationToken)
    {
        AiCostPeriod period = AiCostPeriod.Resolve(request.Month);
        (AiCostsResult result, IReadOnlyList<AiCostRow> rows) = await reportBuilder.BuildAsync(period, cancellationToken);
        Dictionary<Guid, string> names = result.Companies.ToDictionary(c => c.CompanyId, c => c.CompanyName);

        List<AiCompanyCostExcelRow> companies = result.Companies
            .Select(c => new AiCompanyCostExcelRow(
                c.CompanyName, c.CompanyCode, c.PlanText, c.StatusText, c.SpentUsd, c.PreviousUsd, c.RequestCount, c.LimitUsd, c.PercentUsed))
            .ToList();

        List<AiDailyCostExcelRow> days = rows
            .Select(r => new AiDailyCostExcelRow(
                r.Day,
                r.CompanyId is Guid id ? names.GetValueOrDefault(id, string.Empty) : OwnTestsName,
                AiTexts.JobName(r.Job),
                r.Model,
                r.ApiKeyName,
                r.RequestCount,
                r.CostUsd))
            .OrderBy(d => d.Day)
            .ThenBy(d => d.CompanyName, StringComparer.CurrentCulture)
            .ToList();

        byte[] content = excelExporter.Export(new AiCostExcelReport(
            period.Month.ToString("MMMM yyyy", Turkish),
            AppTimeZone.ToTurkeyTime(DateTime.UtcNow),
            result.Summary.TotalUsd,
            companies,
            days));

        return BaseResult<ExportFileResult>.Success(
            new ExportFileResult(content, $"YapayZekaMasraflari_{period.Month:yyyy-MM}.xlsx", FileContentTypes.Excel));
    }
}