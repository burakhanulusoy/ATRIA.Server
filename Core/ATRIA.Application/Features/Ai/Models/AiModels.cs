using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Models;

// Kullanıma hazır anahtar (şifresi çözülmüş). Log'a ve cevaba YAZILMAZ: ToString sadece adını verir.
public class AiKey(Guid? id, string name, string value)
{
    public Guid? Id { get; } = id;
    public string Name { get; } = name;
    public string Value { get; } = value;

    public override string ToString()
    {
        return Name;
    }
}

// Dolar. Ses: dakika başına (Output boş). Diğerleri: 1 milyon token başına.
public record AiPrice(decimal Input, decimal? Output);

public record AiPricedModel(string Name, AiPrice Price);

// Bir işin şu anki modelleri
public record AiJobModels(AiJob Job, AiPricedModel Main, AiPricedModel? Fallback, DateTime? Since, string? PreviousModel);

// AiClient'ın cevabı: Failure boşsa Value doludur
public record AiAnswer<T>(T? Value, AiFailureKind? Failure)
{
    public bool Succeeded
    {
        get { return Failure is null; }
    }
}

// SMS kodu beklenen yeni anahtar. Veritabanına kod doğrulanınca yazılır.
public record PendingAiKey(Guid Id, string Name, string LastFour, string EncryptedValue, DateTime ExpiresAt);

// Süren bir sorun: ne ve ne zamandan beri (UTC)
public record AiProblem(AiFailureKind Kind, DateTime Since);

public record AiJobStatus(AiJob Job, DateTime? FallbackSince, AiProblem? Problem);

public record AiStatusSnapshot(DateTime? LastSuccessAt, AiProblem? ConnectionProblem, IReadOnlyList<AiJobStatus> Jobs);