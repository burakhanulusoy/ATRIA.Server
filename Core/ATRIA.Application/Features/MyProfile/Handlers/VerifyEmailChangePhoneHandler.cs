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

// Profilim > E-postayı değiştir, 2. adım: telefon kodu doğruysa YENİ adrese e-posta kodu gönderir.
// Adımlar ek biletsiz bağlı: e-posta kodu sadece burada gönderilir ve yeni adrese bağlıdır (hedef özeti);
// 3. adıma telefon kodu doğrulanmadan ve başka bir adresle gelinemez.
// Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".
public class VerifyEmailChangePhoneHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    EmailChangeGuard emailGuard,
    VerificationCodeService codeService) : IRequestHandler<VerifyEmailChangePhoneCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(VerifyEmailChangePhoneCommand request, CancellationToken cancellationToken)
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

        // Adres bu arada başka bir hesaba verilmiş olabilir: kod harcanmadan önce yeniden bak
        string newEmail = EmailChangeGuard.Normalize(request.NewEmail);
        string? emailError = await emailGuard.CheckNewEmailAsync(user, newEmail);
        if (emailError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.NewEmail), emailError);
        }

        // 1) Telefon kodu (5 hak, 3 dakika, kayıtlı numaraya bağlı)
        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.EmailChange, request.Code, user.PhoneNumber, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.Code), ProfileMessages.ForVerify(verified));
        }

        // 2) Yeni adrese e-posta kodu
        CodeSendResult sent = await codeService.SendEmailAsync(user, VerificationPurpose.EmailChangeNewEmail, newEmail, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Email(newEmail), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}