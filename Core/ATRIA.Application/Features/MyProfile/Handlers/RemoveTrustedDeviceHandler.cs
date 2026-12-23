using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Tek cihazın güvenini siler. Açık oturum kapanmaz; o cihazda bir sonraki girişte kod sorulur.
// Cihaz sadece kişinin KENDİ listesinde aranır: başkasının cihaz Id'si 404 döner.
public class RemoveTrustedDeviceHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    ITrustedDeviceStore deviceStore,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<RemoveTrustedDeviceCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RemoveTrustedDeviceCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<bool>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        DateTime now = DateTime.UtcNow;
        IReadOnlyList<TrustedDevice> devices = await deviceStore.GetActiveAsync(user.Id, now, cancellationToken);
        TrustedDevice? device = devices.FirstOrDefault(d => d.Id == request.Id);
        if (device is null)
        {
            return BaseResult<bool>.NotFound("Cihaz bulunamadı.");
        }

        device.RevokedAt = now;

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.TrustedDeviceRemoved,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = device.DeviceName
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}