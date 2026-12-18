using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Models;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Profilim > Şifreyi değiştir, 1. adım: mevcut şifre doğruysa kayıtlı telefona kod gönderir.
// Yanlış mevcut şifre girişteki gibi hatalı deneme sayılır: 5'te hesap 15 dakika kilitlenir, kayda yazılır, kilit e-postası
// gider (açık bırakılmış bir bilgisayarda şifre denenmesin diye).
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class RequestPasswordChangeCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    LoginAuditService loginAudit,
    VerificationCodeService codeService) : IRequestHandler<RequestPasswordChangeCodeCommand, BaseResult<PasswordChangeCodeResult>>
{
    public async Task<BaseResult<PasswordChangeCodeResult>> Handle(RequestPasswordChangeCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<PasswordChangeCodeResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<PasswordChangeCodeResult>.Fail(ProfileMessages.NoPhone);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return BaseResult<PasswordChangeCodeResult>.Fail(ProfileMessages.Locked);
        }

        // 1) Mevcut şifre: yanlışsa hatalı deneme sayacı artar (girişle aynı sayaç)
        if (!await userManager.CheckPasswordAsync(user, request.CurrentPassword))
        {
            await userManager.AccessFailedAsync(user);
            bool lockedNow = await userManager.IsLockedOutAsync(user);

            await loginAudit.RecordFailedAsync(new LoginFailure
            {
                Reason = LoginFailureReasons.WrongCurrentPassword,
                User = user,
                Company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null,
                LockedNow = lockedNow
            }, cancellationToken);

            return BaseResult<PasswordChangeCodeResult>.Fail(
                nameof(request.CurrentPassword), lockedNow ? ProfileMessages.Locked : ProfileMessages.WrongCurrentPassword);
        }

        // Doğru şifre önceki yanlış denemeleri sıfırlar (girişteki gibi)
        if (user.AccessFailedCount > 0)
        {
            await userManager.ResetAccessFailedCountAsync(user);
        }

        // 2) Kod (60 saniye, saatte 5 / günde 10, 3 dakika: VerificationCodeService)
        CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.PasswordChange, user.PhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<PasswordChangeCodeResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<PasswordChangeCodeResult>.Success(new PasswordChangeCodeResult(
            ContactMask.Phone(user.PhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}