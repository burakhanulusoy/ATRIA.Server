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

// Profilim > Telefonu değiştir, 1. adım: 24 saat kuralı, mevcut şifre ve yeni numara uygunsa kayıtlı e-postaya kod.
// Sıra: önce 24 saat (bilgi vermez), sonra şifre, en son "numara başka hesapta mı": şifresi olmayan biri numara yoklayamasın.
// Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".
public class RequestPhoneChangeCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    CurrentPasswordChecker passwordChecker,
    PhoneChangeGuard phoneGuard,
    VerificationCodeService codeService) : IRequestHandler<RequestPhoneChangeCodeCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(RequestPhoneChangeCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.NoEmail);
        }

        // 1) E-posta son 24 saatte değiştiyse telefon değişmez
        string? cooldownError = PhoneChangeGuard.CheckCooldown(user, DateTime.UtcNow);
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

        // 3) Yeni numara: şu ankinden farklı, şirkette başka hesapta değil
        string newPhoneNumber = PhoneChangeGuard.Normalize(request.NewPhoneNumber);
        string? phoneError = await phoneGuard.CheckNewPhoneAsync(user, newPhoneNumber, cancellationToken);
        if (phoneError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.NewPhoneNumber), phoneError);
        }

        // 4) Kayıtlı e-postaya kod (kuyruksuz; kod hiçbir yerde saklanmaz)
        CodeSendResult sent = await codeService.SendEmailAsync(user, VerificationPurpose.PhoneChangeEmail, user.Email, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Email(user.Email), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}