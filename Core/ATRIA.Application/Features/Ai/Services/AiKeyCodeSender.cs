using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Yeni anahtarın onay kodunu uygulama sahibinin telefonuna gönderir (ilk gönderim ve "Kodu tekrar gönder")
public class AiKeyCodeSender(VerificationCodeService codeService)
{
    public async Task<BaseResult<CodeSentResult>> SendAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<CodeSentResult>.Fail(BackupCodeMessages.NoPhone);
        }

        CodeSendResult sent = await codeService.SendSmsAsync(user, VerificationPurpose.AiApiKeyChange, user.PhoneNumber, cancellationToken);
        if (!sent.Succeeded)
        {
            return BaseResult<CodeSentResult>.Fail(BackupCodeMessages.ForSend(sent));
        }

        return BaseResult<CodeSentResult>.Success(new CodeSentResult(
            ContactMask.Phone(user.PhoneNumber), sent.ExpiresAt!.Value, sent.ResendAvailableAt!.Value));
    }
}