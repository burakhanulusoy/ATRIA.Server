using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Güvenilen cihazlar > Kaldır
public record RemoveTrustedDeviceCommand(Guid Id) : IRequest<BaseResult<bool>>;