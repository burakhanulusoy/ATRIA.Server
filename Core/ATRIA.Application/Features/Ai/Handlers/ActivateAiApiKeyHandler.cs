using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Ai.Handlers;

// Yeni anahtar, 2. adım: SMS kodu doğruysa yeni anahtara geçilir. Eskisinin şifreli değeri silinir, satırı ve harcaması kalır.
public class ActivateAiApiKeyHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    VerificationCodeService codeService,
    PendingAiKeys pendingKeys,
    IRepository<AiApiKey> keyRepository,
    IAiUsageStore usageStore,
    AiStatusMonitor status,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<ActivateAiApiKeyCommand, BaseResult<AiApiKeyResult>>
{
    public async Task<BaseResult<AiApiKeyResult>> Handle(ActivateAiApiKeyCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<AiApiKeyResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return BaseResult<AiApiKeyResult>.Fail(BackupCodeMessages.NoPhone);
        }

        // Koddan önce: süresi dolmuşsa kod boşuna harcanmasın
        PendingAiKey? pending = await pendingKeys.GetAsync(user.Id);
        if (pending is null)
        {
            return BaseResult<AiApiKeyResult>.Fail(AiTexts.PendingKeyExpired);
        }

        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.AiApiKeyChange, request.Code, user.PhoneNumber, cancellationToken);
        if (!verified.Succeeded)
        {
            return BaseResult<AiApiKeyResult>.Fail(nameof(request.Code), LoginCodeMessages.ForVerify(verified));
        }

        DateTime now = DateTime.UtcNow;
        AiApiKey? previous = await keyRepository.GetFirstAsync(k => k.RetiredAt == null);
        if (previous is not null)
        {
            previous.RetiredAt = now;
            previous.EncryptedValue = null;
        }

        var key = new AiApiKey
        {
            Id = pending.Id,
            Name = pending.Name,
            LastFour = pending.LastFour,
            EncryptedValue = pending.EncryptedValue,
            AddedByName = user.FullName
        };
        keyRepository.Add(key);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.AiApiKeyChanged,
            TargetType = AuditTargetType.AiSettings,
            TargetId = key.Id,
            TargetName = key.Name,
            Summary = previous is null ? "İlk anahtar eklendi" : $"{previous.Name} → {key.Name}"
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await pendingKeys.RemoveAsync(user.Id);
        await status.ResetAllAsync(now);

        IReadOnlyDictionary<Guid, decimal> totals = await usageStore.GetTotalsByKeyAsync(cancellationToken);
        return BaseResult<AiApiKeyResult>.Success(AiResultMapper.ToResult(key, totals.GetValueOrDefault(key.Id)));
    }
}