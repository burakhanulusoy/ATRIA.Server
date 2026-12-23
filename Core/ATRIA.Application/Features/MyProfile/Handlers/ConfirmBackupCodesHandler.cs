using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// "Kaydettim": ekrandaki kodlar şimdi geçerli olur, eski takım aynı kayıtta iptal edilir.
public class ConfirmBackupCodesHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    BackupCodeService backupCodes,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<ConfirmBackupCodesCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ConfirmBackupCodesCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<bool>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        bool? replacedPrevious = await backupCodes.ConfirmAsync(user.Id, request.BatchId, DateTime.UtcNow, cancellationToken);
        if (replacedPrevious is null)
        {
            return BaseResult<bool>.NotFound(BackupCodeMessages.BatchNotFound);
        }

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.BackupCodesCreated,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = replacedPrevious.Value ? "Yenilendi, eski kodlar geçersiz" : "İlk kodlar"
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}