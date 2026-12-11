using ATRIA.Application.Base;
using ATRIA.Application.Features.CompanySettings.Results;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Queries;

// İşlemi yapanın şirketi; Id istenmez (başka şirketin bilgisine ulaşma yolu olmasın)
public record GetCompanySettingsQuery : IRequest<BaseResult<CompanySettingsResult>>;