using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Queries;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Kişinin kendi güvenilen cihazları: bu cihaz en üstte, sonra son kullanılana göre.
public class GetTrustedDevicesHandler(
    ITrustedDeviceStore deviceStore,
    TrustedDeviceService trustedDevices,
    ICurrentUserService currentUser) : IRequestHandler<GetTrustedDevicesQuery, BaseResult<IReadOnlyList<TrustedDeviceResult>>>
{
    public async Task<BaseResult<IReadOnlyList<TrustedDeviceResult>>> Handle(GetTrustedDevicesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<TrustedDevice> devices = await deviceStore.GetActiveAsync(
            currentUser.UserId!.Value, DateTime.UtcNow, cancellationToken);

        List<TrustedDeviceResult> result = devices
            .Select(d => new TrustedDeviceResult(d.Id, d.DeviceName, trustedDevices.IsCurrent(d), d.CreatedAt, d.LastUsedAt, d.ExpiresAt))
            .OrderByDescending(d => d.IsCurrent)
            .ThenByDescending(d => d.LastUsedAt)
            .ToList();

        return BaseResult<IReadOnlyList<TrustedDeviceResult>>.Success(result);
    }
}