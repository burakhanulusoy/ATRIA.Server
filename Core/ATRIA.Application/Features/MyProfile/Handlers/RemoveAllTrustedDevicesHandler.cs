using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Bu cihaz dahil bütün cihazların güvenini siler. Açık oturumlar kapanmaz. Cihaz yoksa kayda bir şey yazılmaz.
public class RemoveAllTrustedDevicesHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    TrustedDeviceService trustedDevices,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<RemoveAllTrustedDevicesCommand, BaseResult<int>>
{
    public async Task<BaseResult<int>> Handle(RemoveAllTrustedDevicesCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<int>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        int count = await trustedDevices.RevokeAllAsync(user.Id, DateTime.UtcNow, cancellationToken);
        if (count == 0)
        {
            return BaseResult<int>.Success(0);
        }

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.TrustedDeviceRemoved,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"Bütün cihazlar ({count})"
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<int>.Success(count);
    }
}