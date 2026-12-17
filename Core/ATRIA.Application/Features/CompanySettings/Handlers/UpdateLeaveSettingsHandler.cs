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

// Müdür ve İK (endpoint kuralı yeterli, ek rol kontrolü yok)
public class UpdateLeaveSettingsHandler(
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<UpdateLeaveSettingsCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateLeaveSettingsCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<bool>.NotFound("Şirket bulunamadı.");
        }
        // İşlem kaydı için değişiklikten ÖNCEKİ değerler
        var changes = new AuditChangeList();
        CompanyLeaveDefaultsChanges.Track(changes, company, request.DefaultAnnualLeaveDays, request.AutoAddPublicHolidays);
        changes.Track("Mazeret izni üst sınırı",
            AuditValueFormat.Days(company.ExcuseLeaveDaysPerYear), AuditValueFormat.Days(request.ExcuseLeaveDaysPerYear));

        // Komuttaki üç alan (yıllık izin, otomatik tatil, mazeret sınırı) şirkete AYNI isimle kopyalanır
        mapper.Map(request, company);


        // Bir şey değiştiyse kayda yaz (şirketle aynı SaveChanges'te)
        if (changes.HasChanges)
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.LeaveSettingsChanged,
                TargetType = AuditTargetType.Company,
                TargetId = company.Id,
                TargetName = "İzin ayarları",
                TargetDetail = company.Name,
                Summary = changes.BuildSummary(),
                Changes = changes.Items
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}