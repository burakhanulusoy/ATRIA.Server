using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekâ masrafları sayfasının ve Excel'in ORTAK hesabı: ikisi hep aynı rakamı gösterir.
public class AiCostReportBuilder(
    IAiUsageStore usageStore,
    CompanyAiAccess access,
    AiSpikeCalculator spikeCalculator,
    IRepository<AiApiKey> keyRepository,
    IRepository<AiLimitAlert> alertRepository,
    IAssistantRatingStore ratingStore)
{
    // Rows: Excel'in günlük sayfası için
    public async Task<(AiCostsResult Result, IReadOnlyList<AiCostRow> Rows)> BuildAsync(AiCostPeriod period, CancellationToken cancellationToken)
    {
        IReadOnlyList<AiCostRow> rows = await ReadAsync(period.Month, period.LastDay, null, cancellationToken);
        IReadOnlyList<AiCostRow> previousRows = await ReadAsync(period.PreviousFrom, period.PreviousTo, null, cancellationToken);

        Dictionary<Guid, decimal> spentByCompany = SumByCompany(rows);
        Dictionary<Guid, decimal> previousByCompany = SumByCompany(previousRows);
        IReadOnlyList<CompanyAiState> states = await access.GetAllAsync(period.Month, period.IsCurrent, spentByCompany);
        AiLimitSettings limits = await access.GetLimitsAsync();
        decimal total = rows.Sum(r => r.CostUsd);

        List<AiCompanyCostResult> companies = states
            .Select(s => BuildCompany(s, rows, previousByCompany.GetValueOrDefault(s.Company.Id), total))
            .OrderByDescending(c => c.SpentUsd)
            .ThenBy(c => c.CompanyName, StringComparer.CurrentCulture)
            .ToList();

        var result = new AiCostsResult(
            period.Month,
            await FindFirstMonthAsync(cancellationToken),
            limits.AllPausedAt,
            BuildSummary(period, rows, previousRows, limits.TotalLimitUsd),
            companies,
            rows.Where(r => r.CompanyId is null).Sum(r => r.CostUsd),
            FillDays(rows, period),
            ShareByJob(rows),
            rows.GroupBy(r => r.Model)
                .Select(g => new AiCostShare(g.Key, g.Sum(r => r.CostUsd)))
                .OrderByDescending(s => s.CostUsd)
                .ToList(),
            await ShareByKeyAsync(rows),
                       period.IsCurrent ? await FindSpikesAsync(states, cancellationToken) : [],
            await CountRatingsAsync(period, cancellationToken));

        return (result, rows);
    }

    // Tek şirketin satırları (tablodaki ayrıntı)
    public async Task<IReadOnlyList<AiCostRow>> ReadCompanyAsync(Guid companyId, AiCostPeriod period, CancellationToken cancellationToken)
    {
        return await ReadAsync(period.Month, period.LastDay, companyId, cancellationToken);
    }

    // Ayın her günü, harcama olmayan gün 0. Süren ayda bugüne kadar.
    public static IReadOnlyList<AiDailyCost> FillDays(IReadOnlyList<AiCostRow> rows, AiCostPeriod period)
    {
        Dictionary<DateOnly, decimal> byDay = rows.GroupBy(r => r.Day).ToDictionary(g => g.Key, g => g.Sum(r => r.CostUsd));

        return Enumerable.Range(0, period.LastDay.Day)
            .Select(i => period.Month.AddDays(i))
            .Select(day => new AiDailyCost(day, byDay.GetValueOrDefault(day)))
            .ToList();
    }

    // Tasarımdaki üç satır: arama, asistan sorularının parçasıdır ve onun içinde görünür
    public static IReadOnlyList<AiCostShare> ShareByJob(IReadOnlyList<AiCostRow> rows)
    {
        return new[] { AiJob.Transcription, AiJob.Summary, AiJob.Assistant }
            .Select(job => new AiCostShare(
                AiTexts.JobName(job),
                rows.Where(r => r.Job == job || (job == AiJob.Assistant && r.Job == AiJob.Search)).Sum(r => r.CostUsd)))
            .ToList();
    }

    // İki gün de dahil (Türkiye günü)
    private async Task<IReadOnlyList<AiCostRow>> ReadAsync(DateOnly from, DateOnly to, Guid? companyId, CancellationToken cancellationToken)
    {
        return await usageStore.GetCostRowsAsync(
            AppTimeZone.TurkeyDayStartUtc(from), AppTimeZone.TurkeyDayStartUtc(to.AddDays(1)), companyId, cancellationToken);
    }

    private static Dictionary<Guid, decimal> SumByCompany(IReadOnlyList<AiCostRow> rows)
    {
        return rows
            .Where(r => r.CompanyId is not null)
            .GroupBy(r => r.CompanyId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.CostUsd));
    }

    private static AiCostSummary BuildSummary(
        AiCostPeriod period, IReadOnlyList<AiCostRow> rows, IReadOnlyList<AiCostRow> previousRows, decimal totalLimit)
    {
        decimal total = rows.Sum(r => r.CostUsd);
        decimal previous = previousRows.Sum(r => r.CostUsd);
        int requestCount = rows.Sum(r => r.RequestCount);

        return new AiCostSummary(
            total,
            totalLimit,
            (int)Math.Floor(total / totalLimit * 100),
            previous,
            period.PreviousFrom,
            period.PreviousTo,
            ChangePercent(total, previous),
            period.IsCurrent ? Math.Round(total / period.LastDay.Day * period.DaysInMonth, 2) : null,
            requestCount,
            requestCount == 0 ? null : Math.Round(total / requestCount, 4));
    }

    private static AiCompanyCostResult BuildCompany(CompanyAiState state, IReadOnlyList<AiCostRow> rows, decimal previous, decimal total)
    {
        return new AiCompanyCostResult(
            state.Company.Id,
            state.Company.Name,
            state.Company.Code,
            DisplayNames.ForSubscriptionPlan(state.Company.Plan),
            state.Setting?.CustomMonthlyLimitUsd is not null,
            state.SpentUsd,
            total == 0 ? 0 : (int)Math.Round(state.SpentUsd / total * 100, MidpointRounding.AwayFromZero),
            previous,
            ChangePercent(state.SpentUsd, previous),
            rows.Where(r => r.CompanyId == state.Company.Id).Sum(r => r.RequestCount),
            state.LimitUsd,
            state.ExtraUsd,
            state.PercentUsed,
            state.Status,
            CompanyAiTexts.ForStatus(state.Status, state.Consent?.Decision),
            state.Consent?.UserName,
            state.Consent?.CreatedAt,
            state.Setting?.ExtraRequestedAt,
            state.Setting?.ExtraRequestTicketId);
    }

    private static int? ChangePercent(decimal current, decimal previous)
    {
        return previous == 0 ? null : (int)Math.Round((current - previous) / previous * 100, MidpointRounding.AwayFromZero);
    }

    // Aynı adlı kayıtlar anahtarın Id'siyle ayrılır; Id'si olmayanlar test modunun satırlarıdır
    private async Task<IReadOnlyList<AiKeyCost>> ShareByKeyAsync(IReadOnlyList<AiCostRow> rows)
    {
        HashSet<Guid> retiredIds = (await keyRepository.GetWhereAsync(k => k.RetiredAt != null)).Select(k => k.Id).ToHashSet();

        return rows
            .GroupBy(r => new { r.ApiKeyId, r.ApiKeyName })
            .Select(g => new AiKeyCost(
                g.Key.ApiKeyName,
                g.Key.ApiKeyId is Guid id && retiredIds.Contains(id),
                g.Sum(r => r.CostUsd)))
            .OrderByDescending(k => k.CostUsd)
            .ToList();
    }

    // Bugün uyarısı gönderilmiş şirketler
    private async Task<IReadOnlyList<AiSpikeResult>> FindSpikesAsync(IReadOnlyList<CompanyAiState> states, CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        List<AiLimitAlert> alerts = await alertRepository.GetWhereAsync(a => a.Kind == AiLimitAlertKind.SpendingSpike && a.Period == today);
        HashSet<Guid?> companyIds = alerts.Select(a => a.CompanyId).ToHashSet();

        var spikes = new List<AiSpikeResult>();
        foreach (CompanyAiState state in states.Where(s => companyIds.Contains(s.Company.Id)))
        {
            AiSpike? spike = await spikeCalculator.FindAsync(state.Company.Id, cancellationToken);
            if (spike is not null)
            {
                spikes.Add(new AiSpikeResult(state.Company.Id, state.Company.Name, spike.TodayUsd, spike.AverageUsd));
            }
        }

        return spikes;
    }

    private async Task<AiAnswerRatings> CountRatingsAsync(AiCostPeriod period, CancellationToken cancellationToken)
    {
        (int liked, int disliked) = await ratingStore.CountAsync(
            AppTimeZone.TurkeyDayStartUtc(period.Month), AppTimeZone.TurkeyDayStartUtc(period.LastDay.AddDays(1)), cancellationToken);
        int total = liked + disliked;

        return new AiAnswerRatings(total, total == 0 ? null : (int)Math.Round(100m * liked / total, MidpointRounding.AwayFromZero));
    }


    private async Task<DateOnly> FindFirstMonthAsync(CancellationToken cancellationToken)
    {
        DateTime? firstAt = await usageStore.GetFirstRecordAtAsync(cancellationToken);
        if (firstAt is null)
        {
            return AiMonth.Current();
        }

        DateTime local = AppTimeZone.ToTurkeyTime(firstAt.Value);
        return new DateOnly(local.Year, local.Month, 1);
    }
}