using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

// Müdür ve İK (endpoint kuralı yeterli). Yeni "uzakta" süresi en geç 30 saniye içinde devreye girer
// (AwayDetectionService her turda şirket ayarlarını yeniden okur).
// (YENİ) Değişen ayarlar işlem kaydına yazılır: "Rapor ayarları değişti", önce / sonra değerleriyle.
public class UpdateReportSettingsHandler(
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper,
    IAuditLog auditLog) : IRequestHandler<UpdateReportSettingsCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateReportSettingsCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<bool>.NotFound("Şirket bulunamadı.");
        }

        // (YENİ) Eski değerleri kopyalamadan ÖNCE alıyoruz. Değişmeyen alan listeye girmez.
        var changes = new AuditChangeList();
        changes.Track("Uzakta sayılma süresi", AuditValueFormat.Minutes(company.AwayAfterMinutes), AuditValueFormat.Minutes(request.AwayAfterMinutes));
        changes.Track("Aktiflik kayıtlarının saklama süresi", AuditValueFormat.Days(company.ActivityRetentionDays), AuditValueFormat.Days(request.ActivityRetentionDays));
        changes.Track("Günlük özetlerin saklama süresi", AuditValueFormat.Months(company.DailySummaryRetentionMonths), AuditValueFormat.Months(request.DailySummaryRetentionMonths));
        changes.Track("İşlem kayıtlarının saklama süresi", AuditValueFormat.Months(company.AuditLogRetentionMonths), AuditValueFormat.Months(request.AuditLogRetentionMonths));
        // Komuttaki dört alan şirkete AYNI isimle kopyalanır.
        mapper.Map(request, company);

        // (YENİ) Bir şey değiştiyse kayda yaz. Kayıt aşağıdaki SaveChangesAsync'le BİRLİKTE gider:
        // ayar kaydedilemezse kayıt da yazılmaz, kayıt yazılamazsa ayar da değişmez.
        if (changes.HasChanges)
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.ReportSettingsChanged,
                TargetType = AuditTargetType.Company,
                TargetId = company.Id,
                TargetName = "Rapor ayarları",
                TargetDetail = company.Name,
                Summary = changes.BuildSummary(),
                Changes = changes.Items
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }




}