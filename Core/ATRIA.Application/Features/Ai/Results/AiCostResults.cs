using ATRIA.Application.Features.Ai.Models;

namespace ATRIA.Application.Features.Ai.Results;

// GET /api/admin/ai/costs: Yapay zekâ masrafları sayfası (onaylı OwnerAiCosts3 ve OwnerAiCostsStates tasarımları). Tutarlar dolar.
public record AiCostsResult(
    DateOnly Month,                                  // Ayın ilk günü
    DateOnly FirstMonth,                             // Ay seçicinin en eski ayı
    DateTime? AllPausedAt,                           // Doluysa "Yapay zekâ bütün şirketlerde kapalı" bandı
    AiCostSummary Summary,
    IReadOnlyList<AiCompanyCostResult> Companies,    // En pahalı önce; hiç harcamayanlar dahil
    decimal OwnTestsUsd,                             // Panelden yapılan denemeler (hiçbir şirkete yazılmaz)
    IReadOnlyList<AiDailyCost> Daily,
    IReadOnlyList<AiCostShare> ByJob,
    IReadOnlyList<AiCostShare> ByModel,
    IReadOnlyList<AiKeyCost> ByKey,
    IReadOnlyList<AiSpikeResult> Spikes,             // "Ege Mimarlık bugün 3 kat harcadı"
    AiAnswerRatings AnswerRatings);                  // "Asistan cevapları: %92 beğenildi, 184 oydan"

// Bütün şirketlerin toplamı. Kimin, hangi cevaba oy verdiği hiçbir yerde görünmez.
public record AiAnswerRatings(int VoteCount, int? LikedPercent);   // Hiç oy yoksa yüzde boş

public record AiCostSummary(
    decimal TotalUsd,
    decimal TotalLimitUsd,
    int PercentUsed,
    decimal PreviousUsd,                             // Karşılaştırılan dönemin toplamı
    DateOnly PreviousFrom,
    DateOnly PreviousTo,
    int? ChangePercent,                              // Karşılaştırılan dönemde harcama yoksa boş
    decimal? EstimatedUsd,                           // Ay sonu tahmini; geçmiş ayda boş
    int RequestCount,
    decimal? AverageUsd);                            // İstek başına; istek yoksa boş

public record AiCompanyCostResult(
    Guid CompanyId,
    string CompanyName,
    string CompanyCode,
    string PlanText,
    bool IsCustomLimit,
    decimal SpentUsd,
    int SharePercent,
    decimal PreviousUsd,
    int? ChangePercent,                              // Boş ve harcama varsa ekranda "yeni"
    int RequestCount,
    decimal LimitUsd,                                // Ek hak dahil
    decimal ExtraUsd,
    int PercentUsed,
    CompanyAiStatus Status,                          // Seçilen ay geçmişse bile BUGÜNKÜ durum
    string StatusText,
    string? DecidedByName,
    DateTime? DecidedAt,
    DateTime? ExtraRequestedAt,
    Guid? ExtraRequestTicketId);

public record AiDailyCost(DateOnly Day, decimal CostUsd);

public record AiCostShare(string Name, decimal CostUsd);

public record AiKeyCost(string Name, bool IsRetired, decimal CostUsd);

public record AiSpikeResult(Guid CompanyId, string CompanyName, decimal TodayUsd, decimal AverageUsd);

// Şirkete tıklayınca açılan ayrıntı
public record AiCompanyCostDetailResult(
    DateOnly Month,
    CompanyAiDetailResult Company,                   // Bugünkü durum, sınır, ek hak ve müdürün kararı
    decimal SpentUsd,                                // Seçilen ayda
    int RequestCount,
    IReadOnlyList<AiDailyCost> Daily,
    IReadOnlyList<AiCostShare> ByJob);