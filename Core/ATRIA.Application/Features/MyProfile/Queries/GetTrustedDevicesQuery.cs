using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Queries;

// Profilim > Güvenilen cihazlar
public record GetTrustedDevicesQuery : IRequest<BaseResult<IReadOnlyList<TrustedDeviceResult>>>;