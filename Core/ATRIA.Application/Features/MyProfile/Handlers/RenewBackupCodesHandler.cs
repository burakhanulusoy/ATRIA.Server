using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Yedek kodları yenile, 2. adım. Eski kodlar burada DEĞİL, "Kaydettim" denince iptal olur (ConfirmBackupCodesHandler).
public class RenewBackupCodesHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    VerificationCodeService codeService,
    BackupCodeService backupCodes,
    IUnitOfWork unitOfWork) : IRequestHandler<RenewBackupCodesCommand, BaseResult<NewBackupCodesResult>>
{
    public async Task<BaseResult<NewBackupCodesResult>> Handle(RenewBackupCodesCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<NewBackupCodesResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<NewBackupCodesResult>.Fail(BackupCodeMessages.NoPhone);
        }

        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.BackupCodeRenewal, request.Code, user.PhoneNumber, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<NewBackupCodesResult>.Fail(nameof(request.Code), LoginCodeMessages.ForVerify(verified));
        }

        NewBackupCodes created = await backupCodes.CreateAsync(user, DateTime.UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<NewBackupCodesResult>.Success(new NewBackupCodesResult(created.BatchId, created.Codes));
    }
}