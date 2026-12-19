using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

// Askıdan çıkarır. Aboneliğin ek süresi de bittiyse önce bitiş ileri alınmalı (yoksa gece işi hemen yeniden askıya alır).
public class ReactivateCompanyCommandHandler(
    IRepository<Company> companyRepository,
    CompanySuspensionService suspensionService,
    IUnitOfWork unitOfWork) : IRequestHandler<ReactivateCompanyCommand, BaseResult<CompanyStatus>>
{
    public async Task<BaseResult<CompanyStatus>> Handle(ReactivateCompanyCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<CompanyStatus>.NotFound(CompanyMessages.NotFound);
        }

        if (company.Status != CompanyStatus.Suspended)
        {
            return BaseResult<CompanyStatus>.Conflict(CompanyMessages.NotSuspended);
        }

        if (SubscriptionRules.IsPastGrace(company.SubscriptionEndDate, AppTimeZone.TodayInTurkey()))
        {
            return BaseResult<CompanyStatus>.Conflict(CompanyMessages.RenewFirst);
        }

        await suspensionService.PrepareReactivationAsync(company, "Uygulama sahibi askıdan çıkardı", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<CompanyStatus>.Success(company.Status);
    }
}