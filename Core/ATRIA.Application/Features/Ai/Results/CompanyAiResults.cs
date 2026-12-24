using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Results;

// ---------- UYGULAMA SAHİBİ ----------

// Yapay zekâ ayarlarındaki "Aylık sınırlar"
public record AiLimitsResult(
    decimal TrialLimitUsd,
    decimal StarterLimitUsd,
    decimal StandardLimitUsd,
    decimal EnterpriseLimitUsd,
    decimal TotalLimitUsd,
    int DailyQuestionLimit,
    DateTime? AllPausedAt);          // Doluysa "Yapay zekâ bütün şirketlerde kapalı" bandı

// Bir şirketin yapay zekâ durumu ve bu ayki hakkı
public record CompanyAiDetailResult(
    Guid CompanyId,
    string CompanyName,
    string PlanText,
    CompanyAiStatus Status,
    string StatusText,
    decimal SpentUsd,
    decimal BaseLimitUsd,
    bool IsCustomLimit,              // Şirkete özel; false ise paketten geliyor
    decimal ExtraUsd,                // Bu ayki ek hak
    decimal LimitUsd,                // İkisinin toplamı
    int PercentUsed,
    DateOnly RenewsOn,
    int DailyQuestionLimit,          // Kişi başı günlük soru, bu şirkette geçerli olan
    bool IsCustomDailyQuestionLimit, // Şirkete özel; false ise ortak sayı
    int CommonDailyQuestionLimit,    // Penceredeki "Ortak sayı: Bütün şirketlerde 30 soru"
    AiConsentDecision? Decision,     // Müdürün son kararı
    string? DecidedByName,
    DateTime? DecidedAt,
    DateTime? ExtraRequestedAt,      // Doluysa "Müdür ek kullanım istedi"
    Guid? ExtraRequestTicketId);

// ---------- MÜDÜR (tutar görmez, sadece yüzde) ----------

// Şirket yönetimindeki "Yapay zekâ" satırı ve açılıştaki yazı
public record CompanyAiResult(
    CompanyAiStatus Status,
    bool ShouldAskConsent,           // true: yazı kendiliğinden açılır
    AiConsentDecision? Decision,
    string? DecidedByName,
    DateTime? DecidedAt,
    int PercentUsed,                 // 0-100
    DateOnly RenewsOn,               // "1 Ocak'ta yenilenir"
    bool HasExtra,                   // "Ek hak dahil"
    bool CanRequestExtra,
    DateTime? ExtraRequestedAt);

public record AiConsentTextResult(
    int Version,
    string Title,
    string Intro,
    IReadOnlyList<AiConsentBenefit> Benefits,
    IReadOnlyList<AiConsentItem> Sent,   // "Gönderilir"
    IReadOnlyList<string> NeverSent,     // "Hiçbir zaman gönderilmez"
    string Note,
    string RecordNote);

// IsNew: müdür eski yazıyı kabul etmişti, bu madde sonradan eklendi ("Yeni" etiketi)
public record AiConsentBenefit(string Title, string Description, bool IsNew = false);

public record AiConsentItem(string Text, bool IsNew = false);

public record AiExtraRequestedResult(Guid TicketId, string TicketNumber);