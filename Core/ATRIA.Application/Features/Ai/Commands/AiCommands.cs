using ATRIA.Application.Base;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Ai.Commands;

// Yeni anahtar, 1. adım: şifre doğruysa anahtar denenir, çalışıyorsa telefona kod gider.
public record AddAiApiKeyCommand(string Name, string ApiKey, string CurrentPassword) : IRequest<BaseResult<AiKeyCheckResult>>;

// "Kodu tekrar gönder"
public record ResendAiKeyCodeCommand : IRequest<BaseResult<CodeSentResult>>;

// Yeni anahtar, 2. adım: kod doğruysa yeni anahtara geçilir, eskisinin değeri silinir.
public record ActivateAiApiKeyCommand(string Code) : IRequest<BaseResult<AiApiKeyResult>>;

// "Bağlantıyı dene"
public record CheckAiConnectionCommand : IRequest<BaseResult<AiConnectionCheckResult>>;

// Model değiştirme penceresindeki "Dene". Hiçbir şey değiştirmez.
public record TestAiModelCommand(AiJob Job, string Model, decimal InputPrice, decimal? OutputPrice) : IRequest<BaseResult<AiModelTestResult>>;

// "Bu modele geç". Model değiştiyse geçmeden önce bir kez daha denenir.
public record ChangeAiModelCommand(AiJob Job, string Model, decimal InputPrice, decimal? OutputPrice, string? FallbackModel)
    : IRequest<BaseResult<AiModelResult>>;

// "Önceki modele dön"
public record RevertAiModelCommand(AiJob Job) : IRequest<BaseResult<AiModelResult>>;