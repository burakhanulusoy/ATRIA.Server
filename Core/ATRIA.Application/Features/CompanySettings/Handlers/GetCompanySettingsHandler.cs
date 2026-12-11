using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Queries;
using ATRIA.Application.Features.CompanySettings.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

public class GetCompanySettingsHandler(
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetCompanySettingsQuery, BaseResult<CompanySettingsResult>>
{
    public async Task<BaseResult<CompanySettingsResult>> Handle(GetCompanySettingsQuery request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<CompanySettingsResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Company? company = await companyRepository.GetByIdAsync(companyId.Value);
        if (company is null)
        {
            return BaseResult<CompanySettingsResult>.NotFound("Şirket bulunamadı.");
        }

        CompanySettingsResult result = mapper.Map<CompanySettingsResult>(company);

        // Kişi sınırının ne kadarı kullanılıyor (hesap açmadaki sayımın aynısı)
        result.UsedSeats = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken);

        // Endpoint zaten sadece Müdür ve İK'ya açık: müdür değilse İK'dır
        bool isManager = currentUser.IsInRole(RoleNames.Manager);
        result.CanEditCompany = isManager;
        result.CanEditLeaveSettings = true;

        return BaseResult<CompanySettingsResult>.Success(result);
    }
}