using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Profilim > Güvenilen cihazlar > Hepsini kaldır (bu cihaz dahil). Cevap: kaldırılan cihaz sayısı.
public record RemoveAllTrustedDevicesCommand : IRequest<BaseResult<int>>;