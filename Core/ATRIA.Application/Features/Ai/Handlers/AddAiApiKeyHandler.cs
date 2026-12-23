using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Ai.Handlers;

// Yeni anahtar, 1. adım: şifre → anahtar dört modelle denenir → çalışıyorsa SMS kodu.
// Bu adımda hiçbir şey değişmez, eski anahtar çalışmaya devam eder.
public class AddAiApiKeyHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    CurrentPasswordChecker passwordChecker,
    IRepository<AiApiKey> keyRepository,
    IMessageEncryptor encryptor,
    AiConfiguration configuration,
    AiModelTester tester,
    AiKeyCodeSender codeSender,
    PendingAiKeys pendingKeys) : IRequestHandler<AddAiApiKeyCommand, BaseResult<AiKeyCheckResult>>
{
    public async Task<BaseResult<AiKeyCheckResult>> Handle(AddAiApiKeyCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<AiKeyCheckResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        // Ortak kontrol Profilim'in "sen" dilindeki mesajını döner; panelde "siz" karşılığı yazılır
        string? passwordError = await passwordChecker.CheckAsync(user, request.CurrentPassword, cancellationToken);
        if (passwordError is not null)
        {
            string message = passwordError == ProfileMessages.Locked ? BackupCodeMessages.Locked : BackupCodeMessages.WrongPassword;
            return BaseResult<AiKeyCheckResult>.Fail(nameof(request.CurrentPassword), message);
        }

        string name = request.Name.Trim();
        string value = request.ApiKey.Trim();

        List<AiApiKey> existing = await keyRepository.GetAllAsync();
        if (existing.Any(k => string.Equals(k.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            return BaseResult<AiKeyCheckResult>.Fail(nameof(request.Name), AiTexts.DuplicateKeyName);
        }

        AiApiKey? active = existing.FirstOrDefault(k => k.RetiredAt is null);
        if (active?.EncryptedValue is not null && encryptor.Decrypt(active.EncryptedValue, active.Id) == value)
        {
            return BaseResult<AiKeyCheckResult>.Fail(nameof(request.ApiKey), AiTexts.SameKey);
        }

        // Denemenin masrafı da bu anahtarın adına yazılır
        var key = new AiKey(Guid.CreateVersion7(), name, value);
        var tests = await tester.TestAllAsync(key, await configuration.GetModelsAsync(), cancellationToken);
        List<AiModelTestResult> results = tests.Select(t => t.Result).ToList();

        if (tests.Any(t => t.Failure == AiFailureKind.InvalidKey))
        {
            return BaseResult<AiKeyCheckResult>.Fail(nameof(request.ApiKey), AiTexts.ForFailure(AiFailureKind.InvalidKey, null));
        }

        if (tests.Any(t => t.Failure == AiFailureKind.NoBalance))
        {
            return BaseResult<AiKeyCheckResult>.Fail(nameof(request.ApiKey), AiTexts.ForFailure(AiFailureKind.NoBalance, null));
        }

        if (results.Any(r => !r.Succeeded))
        {
            return BaseResult<AiKeyCheckResult>.Success(new AiKeyCheckResult(false, DescribeProblem(results), results, null));
        }

        BaseResult<CodeSentResult> sent = await codeSender.SendAsync(user, cancellationToken);
        if (!sent.IsSuccessful)
        {
            return BaseResult<AiKeyCheckResult>.Fail(sent.Errors!.First().ErrorMessage);
        }

        pendingKeys.Set(user.Id, new PendingAiKey(
            key.Id!.Value, name, value[^4..], encryptor.Encrypt(value, key.Id.Value), DateTime.UtcNow + PendingAiKeys.Lifetime));

        return BaseResult<AiKeyCheckResult>.Success(new AiKeyCheckResult(true, "Anahtar çalışıyor, dört modele de erişebiliyor.", results, sent.Data));
    }

    private static string DescribeProblem(List<AiModelTestResult> results)
    {
        List<AiModelTestResult> failed = results.Where(r => !r.Succeeded).ToList();
        return $"{string.Join(", ", failed.Select(r => r.JobName))} çalışmıyor. {failed[0].Error}";
    }
}