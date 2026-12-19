using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

// Şirket kimliğini değiştirir. Kod değişmez (girişte kullanılıyor). Değişiklik yoksa kayıt yazılmaz.
public class UpdateCompanyIdentityCommandHandler(
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateCompanyIdentityCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateCompanyIdentityCommand request, CancellationToken cancellationToken)
    {
        // GetByIdAsync takip eder: alanlara yazmak yeter, SaveChanges kaydeder
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<bool>.NotFound(CompanyMessages.NotFound);
        }

        string name = request.Name.Trim();
        string sector = request.Sector.Trim();
        string taxOffice = request.TaxOffice.Trim();
        string email = request.Email.Trim().ToLowerInvariant();
        string address = request.Address.Trim();

        var changes = new AuditChangeList();
        changes.Track("Şirket adı", company.Name, name);
        changes.Track("Sektör", company.Sector, sector);
        changes.Track("Vergi dairesi", company.TaxOffice, taxOffice);
        changes.Track("Vergi no", company.TaxNumber, request.TaxNumber);
        changes.Track("Telefon", company.Phone, request.Phone);
        changes.Track("E-posta", company.Email, email);
        changes.Track("Adres", company.Address, address);

        if (!changes.HasChanges)
        {
            return BaseResult<bool>.Success(true);
        }

        company.Name = name;
        company.Sector = sector;
        company.TaxOffice = taxOffice;
        company.TaxNumber = request.TaxNumber;
        company.Phone = request.Phone;
        company.Email = email;
        company.Address = address;

        // Şirketle aynı SaveChanges'te; şirketin işlem kaydında yapan "Atria"
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.CompanyIdentityChanged,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = company.Name,
            TargetDetail = company.Code,
            Summary = changes.BuildSummary(),
            Changes = changes.Items,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}