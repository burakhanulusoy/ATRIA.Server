using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

// Müdür ve İK (endpoint kuralı yeterli). Yeni "uzakta" süresi en geç 30 saniye içinde devreye girer
// (AwayDetectionService her turda şirket ayarlarını yeniden okur).
public class UpdateReportSettingsHandler(
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<UpdateReportSettingsCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateReportSettingsCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<bool>.NotFound("Şirket bulunamadı.");
        }

        // Komuttaki üç alan şirkete AYNI isimle kopyalanır
        mapper.Map(request, company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}