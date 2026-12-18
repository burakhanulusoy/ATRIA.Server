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

// Profilim > E-postayı değiştir, 1. adım: 24 saat kuralı, mevcut şifre ve yeni adres uygunsa kayıtlı telefona SMS kodu.
// Sıra: önce 24 saat (bilgi vermez), sonra şifre, en son "adres başka hesapta mı": şifresi olmayan biri adres yoklayamasın.
// Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".
public class RequestEmailChangeCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    CurrentPasswordChecker passwordChecker,
    EmailChangeGuard emailGuard,
    VerificationCodeService codeService) : IRequestHandler<RequestEmailChangeCodeCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(RequestEmailChangeCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.NoPhone);
        }

        // 1) Telefon son 24 saatte değiştiyse e-posta değişmez
        string? cooldownError = EmailChangeGuard.CheckCooldown(user, DateTime.UtcNow);
        if (cooldownError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(cooldownError);
        }

        // 2) Mevcut şifre (yanlışsa hatalı deneme sayılır, 5'te kilit)
        string? passwordError = await passwordChecker.CheckAsync(user, request.CurrentPassword, cancellationToken);
        if (passwordError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.CurrentPassword), passwordError);
        }

        // 3) Yeni adres: şu ankinden farklı, başka hesapta değil
        string newEmail = EmailChangeGuard.Normalize(request.NewEmail);
        string? emailError = await emailGuard.CheckNewEmailAsync(user, newEmail);
        if (emailError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.NewEmail), emailError);
        }

        // 4) Kayıtlı telefona SMS kodu
        CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.EmailChange, user.PhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Phone(user.PhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}