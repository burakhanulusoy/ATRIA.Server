using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Commands;

public record RemoveCompanyLogoCommand : IRequest<BaseResult<bool>>;