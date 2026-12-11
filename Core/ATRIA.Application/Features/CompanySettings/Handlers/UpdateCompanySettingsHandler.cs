using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

public class UpdateCompanySettingsHandler(
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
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

        // Komuttaki alanlar şirketin aynı adlı alanlarına yazılır. Kimlik ve abonelik alanları komutta YOK; dokunulmaz.
        // Yeni izin hakkı sadece YENİ eklenen kişilere uygulanır (mevcut profiller değişmez; tasarımdaki açıklama).
        mapper.Map(request, company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}