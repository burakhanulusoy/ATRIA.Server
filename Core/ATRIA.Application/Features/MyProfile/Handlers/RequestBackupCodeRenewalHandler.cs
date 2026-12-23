using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Yedek kodları yenile, 1. adım. Yanlış şifre girişteki gibi hatalı deneme sayılır (CurrentPasswordChecker).
public class RequestBackupCodeRenewalHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    CurrentPasswordChecker passwordChecker,
    VerificationCodeService codeService) : IRequestHandler<RequestBackupCodeRenewalCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(RequestBackupCodeRenewalCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<CodeSentResult>.Fail(BackupCodeMessages.NoPhone);
        }

        // Ortak kontrol Profilim'in "sen" dilindeki mesajını döner; panelde "siz" karşılığı yazılır
        string? passwordError = await passwordChecker.CheckAsync(user, request.CurrentPassword, cancellationToken);
        if (passwordError is not null)
        {
            string message = passwordError == ProfileMessages.Locked ? BackupCodeMessages.Locked : BackupCodeMessages.WrongPassword;
            return BaseResult<CodeSentResult>.Fail(nameof(request.CurrentPassword), message);
        }

        CodeSendResult sent = await codeService.SendSmsAsync(
            user, VerificationPurpose.BackupCodeRenewal, user.PhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(BackupCodeMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Phone(user.PhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}