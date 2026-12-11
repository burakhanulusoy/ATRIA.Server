using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

public class RemoveCompanyLogoHandler(
    IRepository<Company> companyRepository,
    IImageStorage imageStorage,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<RemoveCompanyLogoCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RemoveCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<bool>.Forbidden("Şirket logosunu sadece müdür değiştirebilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<bool>.NotFound("Şirket bulunamadı.");
        }

        if (company.LogoUrl is null)
        {
            return BaseResult<bool>.Success(true);
        }

        // Önce kayıt temizlenir (kimse artık bu adresi göstermez), sonra dosya silinir
        string logoUrl = company.LogoUrl;
        company.LogoUrl = null;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await imageStorage.DeleteCompanyLogoAsync(logoUrl, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}