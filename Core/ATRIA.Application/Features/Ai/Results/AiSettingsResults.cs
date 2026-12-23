using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Results;

// GET /api/admin/ai/settings: Yapay zekâ ayarları sayfası (onaylı OwnerAiSettings tasarımı)
public record AiSettingsResult(
    AiStatusResult Status,
    IReadOnlyList<AiApiKeyResult> Keys,
    IReadOnlyList<AiModelResult> Models,
    AiLimitsResult Limits);

// Üstteki bant. IsTestMode: "Test modu açık" kutusu ayrıca görünür.
public record AiStatusResult(
    AiConnectionState State,
    string Title,
    string Message,
    DateTime? Since,             // Sorunun başladığı an (UTC); sorun yoksa boş
    DateTime? LastSuccessAt,     // Son çalışan istek (UTC)
    bool IsTestMode);

public enum AiConnectionState
{
    Working = 1,
    NotChecked = 2,      // Uygulama yeni açıldı, henüz istek gitmedi
    NoKey = 3,
    InvalidKey = 4,
    NoBalance = 5,
    Unavailable = 6,
    ModelProblem = 7,    // Bir işin modeli çalışmıyor, yedeği yok ya da o da çalışmıyor
    FallbackInUse = 8
}

public record AiApiKeyResult(
    Guid Id,
    string Name,
    string LastFour,
    string AddedByName,
    DateTime StartedAt,
    DateTime? RetiredAt,         // Boşsa kullanılan anahtar
    decimal TotalCostUsd);

public record AiModelResult(
    AiJob Job,
    string JobName,              // "Toplantı özeti"
    string JobDescription,       // "Kısa özet, kararlar, konular"
    string Model,
    decimal InputPrice,
    decimal? OutputPrice,
    string PriceUnit,            // "dakika başına" ya da "1 milyon kelime parçası"
    DateTime? Since,             // Boşsa kurulumdan beri
    string? FallbackModel,
    bool CanHaveFallback,
    IReadOnlyList<string> FallbackOptions,   // Fiyatı bilinen, bu işe uygun modeller
    string? PreviousModel);      // Doluysa "Önceki modele dön" görünür

// Bir modelin denenmesi
public record AiModelTestResult(
    AiJob Job,
    string JobName,
    string Model,
    bool Succeeded,
    string? Error,
    int DurationMs,
    decimal CostUsd,
    string? SampleText);         // Hazır örnekle çıkan sonuç (şirket verisi kullanılmaz)

// Yeni anahtar denendi. CanActivate false ise SMS gitmedi, eski anahtar çalışmaya devam ediyor.
public record AiKeyCheckResult(bool CanActivate, string Message, IReadOnlyList<AiModelTestResult> Models, CodeSentResult? Code);

public record AiConnectionCheckResult(AiStatusResult Status, IReadOnlyList<AiModelTestResult> Models);