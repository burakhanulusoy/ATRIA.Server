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

// Profilim > E-postayı değiştir, 3. adımda "Kodu tekrar gönder". Sadece o adrese açık bir kod varsa çalışır:
// açık kod ancak 2. adımda (telefon kodu doğrulanınca) oluşur. Yeni kod eskisini geçersiz kılar; 60 saniye kuralı geçerli.
// Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".
public class ResendEmailChangeCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    VerificationCodeService codeService) : IRequestHandler<ResendEmailChangeCodeCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(ResendEmailChangeCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        string newEmail = EmailChangeGuard.Normalize(request.NewEmail);
        if (!await codeService.HasOpenCodeAsync(user, VerificationPurpose.EmailChangeNewEmail, newEmail, cancellationToken))
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.EmailCodeMissing);
        }

        CodeSendResult sent = await codeService.SendEmailAsync(user, VerificationPurpose.EmailChangeNewEmail, newEmail, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Email(newEmail), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}