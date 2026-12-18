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

// Profilim > Telefonu değiştir, 2. adım: e-posta kodu doğruysa YENİ numaraya SMS kodu gönderir.
// Adımlar ek biletsiz bağlı: SMS kodu sadece burada gönderilir ve yeni numaraya bağlıdır (hedef özeti);
// 3. adıma e-posta kodu doğrulanmadan ve başka bir numarayla gelinemez.
// Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".
public class VerifyPhoneChangeEmailHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    PhoneChangeGuard phoneGuard,
    VerificationCodeService codeService) : IRequestHandler<VerifyPhoneChangeEmailCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(VerifyPhoneChangeEmailCommand request, CancellationToken cancellationToken)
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

        // Numara bu arada başka bir hesaba verilmiş olabilir: kod harcanmadan önce yeniden bak
        string newPhoneNumber = PhoneChangeGuard.Normalize(request.NewPhoneNumber);
        string? phoneError = await phoneGuard.CheckNewPhoneAsync(user, newPhoneNumber, cancellationToken);
        if (phoneError is not null)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.NewPhoneNumber), phoneError);
        }

        // 1) E-posta kodu (5 hak, 3 dakika, kayıtlı adrese bağlı)
        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.PhoneChangeEmail, request.Code, user.Email, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(nameof(request.Code), ProfileMessages.ForVerify(verified));
        }

        // 2) Yeni numaraya SMS kodu (hesabın SMS sınırına ve pompalama kontrolüne tabi)
        CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.PhoneChangeNewPhone, newPhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Phone(newPhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}