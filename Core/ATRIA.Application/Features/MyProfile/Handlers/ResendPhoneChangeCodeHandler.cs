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

// Profilim > Telefonu değiştir, 3. adımda "Kodu tekrar gönder". Sadece o numaraya açık bir kod varsa çalışır:
// açık kod ancak 2. adımda (e-posta kodu doğrulanınca) oluşur. Yeni kod eskisini geçersiz kılar; 60 saniye kuralı geçerli.
// Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".
public class ResendPhoneChangeCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    VerificationCodeService codeService) : IRequestHandler<ResendPhoneChangeCodeCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(ResendPhoneChangeCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        string newPhoneNumber = PhoneChangeGuard.Normalize(request.NewPhoneNumber);
        if (!await codeService.HasOpenCodeAsync(user, VerificationPurpose.PhoneChangeNewPhone, newPhoneNumber, cancellationToken))
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.PhoneCodeMissing);
        }

        CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.PhoneChangeNewPhone, newPhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(ProfileMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Phone(newPhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}