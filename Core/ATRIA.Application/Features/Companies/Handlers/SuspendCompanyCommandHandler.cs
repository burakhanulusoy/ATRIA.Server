using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

// Elle askıya alma: giriş ve şifre sıfırlama kapanır, açık oturumlar en geç 1 dakikada düşer, veri silinmez, müdürlere e-posta
public class SuspendCompanyCommandHandler(
    IRepository<Company> companyRepository,
    CompanySuspensionService suspensionService) : IRequestHandler<SuspendCompanyCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(SuspendCompanyCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<bool>.NotFound(CompanyMessages.NotFound);
        }

        if (company.Status == CompanyStatus.Suspended)
        {
            return BaseResult<bool>.Conflict(CompanyMessages.AlreadySuspended);
        }

        await suspensionService.SuspendAsync(company, request.Reason, request.Note, byPlatform: true, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}