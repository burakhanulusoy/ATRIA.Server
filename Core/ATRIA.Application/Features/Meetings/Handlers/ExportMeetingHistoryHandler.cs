using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.WorkTasks.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantı tablosunun Excel'i (iki sayfa: "Görevler" ve "Toplantılar"). Liste ekranıyla aynı filtre ve aynı görünürlük.
// Sadece müdür, İK ve departman yöneticisi (14 Aralık 2026 kararı). Aralık en fazla 12 ay (validator).
public class ExportMeetingHistoryHandler(
    MeetingHistoryAccess historyAccess,
    IMeetingReadService meetingReadService,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
        IAuditLog auditLog,
    CompanyLogoLoader logoLoader,
    IMeetingHistoryExcelExporter excelExporter) : IRequestHandler<ExportMeetingHistoryQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(ExportMeetingHistoryQuery request, CancellationToken cancellationToken)
    {
        MeetingHistoryViewer? viewer = await historyAccess.LoadViewerAsync();
        if (viewer is null)
        {
            return BaseResult<ExportFileResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        if (!MeetingHistoryPolicy.CanExport(viewer))
        {
            return BaseResult<ExportFileResult>.Forbidden("Toplantı tablosunu müdür, İK ve departman yöneticileri indirebilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(viewer.CompanyId);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        DateOnly today = AppTimeZone.TodayInTurkey();
        var (from, to) = MeetingHistoryDates.Resolve(request.From, request.To, today);
        MeetingHistoryFilter filter = MeetingHistoryDates.ToFilter(from, to, request.Type, request.DepartmentId, request.Search);
        MeetingHistoryScope scope = MeetingHistoryPolicy.ToScope(viewer);

        IReadOnlyList<MeetingHistoryRow> meetings = await meetingReadService.GetHistoryAsync(scope, filter, cancellationToken);
        IReadOnlyList<MeetingTaskExportRow> tasks = await meetingReadService.GetHistoryTasksAsync(scope, filter, cancellationToken);

        string filterDescription = await DescribeFilterAsync(request, from, to);
        var report = new MeetingHistoryExcelReport(
            company.Name,
            filterDescription,
            AppTimeZone.ToTurkeyTime(DateTime.UtcNow),
            meetings.Select(ToMeetingRow).ToList(),
            tasks.Select(t => ToTaskRow(t, today)).ToList(),
            await logoLoader.LoadEmbeddableAsync(company, cancellationToken));

        byte[] content = excelExporter.Export(report);

        // Dosya adında Türkçe karakter yok: her işletim sisteminde ve e-posta ekinde sorunsuz
        string fileName = $"Toplantilar_{company.Code}_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.xlsx";


        // İşlem kaydı: süzgeç ve satır sayıları. Kayıt yazılamazsa dosya verilmez.
        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.MeetingHistoryExported,
            TargetType = AuditTargetType.Report,
            TargetName = "Toplantı kayıtları",
            Summary = filterDescription,
            Details =
            [
                new AuditLogDetail { Label = "Süzgeç", Value = filterDescription },
                new AuditLogDetail { Label = "Toplantı sayısı", Value = meetings.Count.ToString() },
                new AuditLogDetail { Label = "Görev sayısı", Value = tasks.Count.ToString() }
            ]
        }, cancellationToken);


        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Excel));
    }

    private static MeetingExcelRow ToMeetingRow(MeetingHistoryRow row)
    {
        return new MeetingExcelRow(
            AppTimeZone.ToTurkeyTime(row.StartedAt),
            row.Title,
            DisplayNames.ForMeetingType(row.Type),
            row.DepartmentName,
            $"{row.CreatedByFirstName} {row.CreatedByLastName}",
            row.AttendeeCount,
            MeetingHistoryDates.DurationMinutes(row.StartedAt, row.EndedAt),
            row.TaskCount);
    }

    // Durum canlı (Excel'in indirildiği güne göre): Gecikti ve "geç yapıldı" Görevlerim'deki kurallarla aynı
    private static MeetingTaskExcelRow ToTaskRow(MeetingTaskExportRow row, DateOnly today)
    {
        bool isOverdue = WorkTaskRules.IsOverdue(row.Status, row.DueDate, today);

        DateOnly? completedOn = null;
        if (row.CompletedAt is not null)
        {
            completedOn = DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(row.CompletedAt.Value));
        }

        return new MeetingTaskExcelRow(
            AppTimeZone.ToTurkeyTime(row.MeetingStartedAt),
            row.MeetingTitle,
            row.Title,
            $"{row.AssigneeFirstName} {row.AssigneeLastName}",
            row.DepartmentName,
            row.DueDate,
            DisplayNames.ForWorkTaskStatus(row.Status, isOverdue),
            isOverdue,
            completedOn,
            WorkTaskRules.CompletedLate(row.CompletedAt, row.DueDate));
    }

    // Dosyanın 2. satırı: "Tarih: 15.11.2026 - 14.12.2026 · Tür: Departman toplantısı · Departman: Yazılım"
    // Dosya başkasına gönderildiğinde hangi aralığın ve filtrenin indirildiği anlaşılsın.
    private async Task<string> DescribeFilterAsync(ExportMeetingHistoryQuery request, DateOnly from, DateOnly to)
    {
        var parts = new List<string> { $"Tarih: {from:dd.MM.yyyy} - {to:dd.MM.yyyy}" };

        if (request.Type is not null)
        {
            parts.Add($"Tür: {DisplayNames.ForMeetingType(request.Type.Value)}");
        }

        if (request.DepartmentId is not null)
        {
            Department? department = await departmentRepository.GetByIdAsync(request.DepartmentId.Value);
            parts.Add($"Departman: {department?.Name ?? "-"}");
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            parts.Add($"Arama: \"{request.Search.Trim()}\"");
        }

        return string.Join(" · ", parts);
    }
}