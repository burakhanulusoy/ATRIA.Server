using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using System.Globalization;

namespace ATRIA.Application.Features.AuditLogs.Handlers;

// İşlem kaydının Excel'i: listedeki süzgecin bütün sonuçları, yeniden eskiye. İndirme de kayda girer (audit.excel);
// kayıt yazılamazsa dosya verilmez. Çok büyük dosya sunucuyu yormasın diye en fazla 50.000 kayıt.
public class ExportAuditLogsHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IAuditLogReadService auditLogReadService,
    IAuditLogExcelExporter excelExporter,
    CompanyLogoLoader logoLoader,
    IAuditLog auditLog) : IRequestHandler<ExportAuditLogsQuery, BaseResult<ExportFileResult>>
{
    public const int MaxRows = 50_000;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<ExportFileResult>> Handle(ExportAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!AuditLogAccess.CanView(currentUser))
        {
            return BaseResult<ExportFileResult>.Forbidden(AuditLogAccess.ForbiddenMessage);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        DateOnly today = AppTimeZone.TodayInTurkey();
        var (from, to) = AuditLogPeriod.Resolve(request.From, request.To, today);
        AuditLogQueryFilter filter = AuditLogFilterBuilder.Build(request, today);

        int count = await auditLogReadService.CountAsync(filter, cancellationToken);
        if (count > MaxRows)
        {
            return BaseResult<ExportFileResult>.Fail(
                $"Excel'e en fazla {MaxRows.ToString("N0", Turkish)} kayıt aktarılabilir; bu süzgece {count.ToString("N0", Turkish)} kayıt uyuyor. Dönemi ya da süzgeci daraltın.",
                ErrorType.Validation);
        }

        List<AuditLog> logs = await auditLogReadService.GetForExportAsync(filter, cancellationToken);

        string filterDescription = AuditLogFilterDescriber.Describe(request, from, to, logs);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);
        byte[]? logo = await logoLoader.LoadEmbeddableAsync(company, cancellationToken);

        List<AuditLogExcelRow> rows = logs.Select(AuditLogItemMapper.ToExcelRow).ToList();
        byte[] content = excelExporter.Export(new AuditLogExcelReport(company.Name, filterDescription, generatedAt, rows, logo));

        // Dosya adında Türkçe karakter yok: her işletim sisteminde ve e-posta ekinde sorunsuz
        string fileName = $"IslemKaydi_{company.Code}_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.xlsx";

        // İşlem kaydı: süzgeç ve kayıt sayısı. Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.AuditLogExported,
            TargetType = AuditTargetType.Report,
            TargetName = "İşlem kaydı",
            Summary = filterDescription,
            Details =
            [
                new AuditLogDetail { Label = "Süzgeç", Value = filterDescription },
                new AuditLogDetail { Label = "Kayıt sayısı", Value = rows.Count.ToString() }
            ]
        }, cancellationToken);

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Excel));
    }
}