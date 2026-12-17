using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Application.Features.CompanySettings.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

public class UpdateCompanySettingsHandler(
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IAuditLog auditLog,
    IMapper mapper) : IRequestHandler<UpdateCompanySettingsCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateCompanySettingsCommand request, CancellationToken cancellationToken)
    {
        // Endpoint Müdür ve İK'ya açık; bu işlem SADECE müdürün (İK izin ayarlarını kendi işlemiyle değiştirir)
        if (!currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<bool>.Forbidden("Şirket bilgilerini sadece müdür değiştirebilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<bool>.NotFound("Şirket bulunamadı.");
        }

        // İşlem kaydı için değişiklikten ÖNCEKİ değerler (değişmeyen alan listeye girmez)
        AuditChangeList changes = TrackChanges(company, request);

        // Komuttaki alanlar şirketin aynı adlı alanlarına yazılır. Kimlik ve abonelik alanları komutta YOK; dokunulmaz.
        // Yeni izin hakkı sadece YENİ eklenen kişilere uygulanır (mevcut profiller değişmez; tasarımdaki açıklama).
        mapper.Map(request, company);


        // Bir şey değiştiyse kayda yaz (şirketle aynı SaveChanges'te)
        if (changes.HasChanges)
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.CompanySettingsChanged,
                TargetType = AuditTargetType.Company,
                TargetId = company.Id,
                TargetName = "Şirket bilgileri",
                TargetDetail = company.Name,
                Summary = changes.BuildSummary(),
                Changes = changes.Items
            }, cancellationToken);
        }


        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }


    // Şirket iletişim bilgileri kişisel veri değil, değerleriyle yazılır
    private static AuditChangeList TrackChanges(Company company, UpdateCompanySettingsCommand request)
    {
        var changes = new AuditChangeList();
        changes.Track("Telefon", company.Phone, request.Phone);
        changes.Track("E-posta", company.Email, request.Email);
        changes.Track("Adres", company.Address, request.Address);
        changes.Track("Mesai başlangıcı", AuditValueFormat.Time(company.WorkStartTime), AuditValueFormat.Time(request.WorkStartTime));
        changes.Track("Mesai bitişi", AuditValueFormat.Time(company.WorkEndTime), AuditValueFormat.Time(request.WorkEndTime));
        changes.Track("Çalışma günleri", AuditValueFormat.WorkDayList(company.WorkDays), AuditValueFormat.WorkDayList(request.WorkDays));
        changes.Track("Öğle arası", LunchBreak(company.LunchStartTime, company.LunchEndTime), LunchBreak(request.LunchStartTime, request.LunchEndTime));
        CompanyLeaveDefaultsChanges.Track(changes, company, request.DefaultAnnualLeaveDays, request.AutoAddPublicHolidays);
        changes.Track("Toplantı kapasitesi", AuditValueFormat.People(company.MeetingCapacity), AuditValueFormat.People(request.MeetingCapacity));
        return changes;
    }

    // "12:00-13:00", ikisi de boşsa "Yok"
    private static string LunchBreak(TimeOnly? start, TimeOnly? end)
    {
        if (start is null || end is null)
        {
            return "Yok";
        }

        return $"{AuditValueFormat.Time(start)}-{AuditValueFormat.Time(end)}";
    }

}