using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.SystemHealth.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.SystemHealth.Helpers;

// Kontrol sonuçlarından ekrandaki geçmişi çıkarır: 2 saatlik kutular, çalışma yüzdesi, yavaşlama ve veri yok olayları.
// Veritabanından bağımsız (saf hesap). Listeler zamana göre sıralı gelir.
public static class HealthHistoryCalculator
{
    // Bir sonucun temsil ettiği süre: sonraki kontrole kadar, en fazla SampleCoverage
    private readonly record struct Span(ServiceHealthStatus Status, DateTime Start, TimeSpan Length);

    public static List<HealthCellResult> BuildCells(IReadOnlyList<HealthSampleRow> serviceSamples, DateTime historyStart, DateTime nowUtc)
    {
        TimeSpan cellLength = TimeSpan.FromHours(SystemHealthRules.CellHours);

        ILookup<int, Span> spansByCell = ToSpans(serviceSamples, nowUtc)
            .Where(s => s.Start >= historyStart)
            .ToLookup(s => (int)((s.Start - historyStart) / cellLength));

        var cells = new List<HealthCellResult>(SystemHealthRules.CellCount);
        for (int i = 0; i < SystemHealthRules.CellCount; i++)
        {
            bool isUpcoming = historyStart + i * cellLength > nowUtc;
            cells.Add(isUpcoming ? new HealthCellResult(HealthCellStatus.Upcoming, 0) : ToCell(spansByCell[i].ToList()));
        }

        return cells;
    }

    // Cevap verdiği süre / ölçülen süre. Yavaş da "çalışıyor" sayılır; veri yok ve geliştirme modu hesaba girmez.
    public static decimal? UptimePercent(IReadOnlyList<HealthSampleRow> serviceSamples, DateTime nowUtc)
    {
        List<Span> measured = ToSpans(serviceSamples, nowUtc).Where(s => s.Status != ServiceHealthStatus.Disabled).ToList();

        double total = measured.Sum(s => s.Length.TotalSeconds);
        if (total <= 0)
        {
            return null;
        }

        double down = measured.Where(s => s.Status == ServiceHealthStatus.Down).Sum(s => s.Length.TotalSeconds);

        // Aşağı yuvarlanır: kısa bir kesinti bile varsa 100 yazmasın
        return Math.Floor((decimal)((total - down) / total) * 10000m) / 100m;
    }

    // Şu anki kesintinin başlangıcı: sondan geriye doğru kesintisiz Down sonuçların ilki
    public static DateTime? DownSince(IReadOnlyList<HealthSampleRow> serviceSamples)
    {
        DateTime? since = null;
        for (int i = serviceSamples.Count - 1; i >= 0 && serviceSamples[i].Status == ServiceHealthStatus.Down; i--)
        {
            since = serviceSamples[i].CheckedAt;
        }

        return since;
    }

    // Üst üste en az 2 yavaş sonuç. End boşsa hâlâ yavaş. Arada API kapandıysa (veri yok) dönem orada biter.
    public static List<(DateTime Start, DateTime? End)> SlowPeriods(IReadOnlyList<HealthSampleRow> serviceSamples)
    {
        var periods = new List<(DateTime Start, DateTime? End)>();

        for (int i = 0; i < serviceSamples.Count; i++)
        {
            if (serviceSamples[i].Status != ServiceHealthStatus.Slow)
            {
                continue;
            }

            int last = i;
            while (last + 1 < serviceSamples.Count
                && serviceSamples[last + 1].Status == ServiceHealthStatus.Slow
                && serviceSamples[last + 1].CheckedAt - serviceSamples[last].CheckedAt <= SystemHealthRules.GapThreshold)
            {
                last++;
            }

            if (last - i + 1 >= SystemHealthRules.FailuresToConfirm)
            {
                DateTime? end = null;
                if (last + 1 < serviceSamples.Count)
                {
                    DateTime coveredUntil = serviceSamples[last].CheckedAt + SystemHealthRules.SampleCoverage;
                    DateTime next = serviceSamples[last + 1].CheckedAt;
                    end = next < coveredUntil ? next : coveredUntil;
                }

                periods.Add((serviceSamples[i].CheckedAt, end));
            }

            i = last;
        }

        return periods;
    }

    // İki kontrol arası 15 dakikayı geçtiyse API kapalıydı (bütün servislerin kontrol anları ortak)
    public static List<(DateTime Start, DateTime End)> Gaps(IReadOnlyList<HealthSampleRow> allSamples)
    {
        List<DateTime> checkTimes = allSamples.Select(s => s.CheckedAt).Distinct().ToList();

        return checkTimes.Zip(checkTimes.Skip(1))
            .Where(pair => pair.Second - pair.First > SystemHealthRules.GapThreshold)
            .ToList();
    }

    private static HealthCellResult ToCell(List<Span> spans)
    {
        if (spans.Count == 0)
        {
            return new HealthCellResult(HealthCellStatus.NoData, 0);
        }

        // Kutunun rengi içindeki en kötü sonuç
        if (spans.Any(s => s.Status == ServiceHealthStatus.Down))
        {
            return new HealthCellResult(HealthCellStatus.Down, Minutes(spans, ServiceHealthStatus.Down));
        }

        if (spans.Any(s => s.Status == ServiceHealthStatus.Slow))
        {
            return new HealthCellResult(HealthCellStatus.Slow, Minutes(spans, ServiceHealthStatus.Slow));
        }

        return spans.All(s => s.Status == ServiceHealthStatus.Disabled)
            ? new HealthCellResult(HealthCellStatus.Disabled, 0)
            : new HealthCellResult(HealthCellStatus.Healthy, 0);
    }

    private static int Minutes(List<Span> spans, ServiceHealthStatus status)
    {
        double minutes = spans.Where(s => s.Status == status).Sum(s => s.Length.TotalMinutes);
        return Math.Max((int)Math.Round(minutes), 1);
    }

    private static List<Span> ToSpans(IReadOnlyList<HealthSampleRow> samples, DateTime nowUtc)
    {
        var spans = new List<Span>(samples.Count);
        for (int i = 0; i < samples.Count; i++)
        {
            DateTime next = i + 1 < samples.Count ? samples[i + 1].CheckedAt : nowUtc;
            TimeSpan length = next - samples[i].CheckedAt;

            spans.Add(new Span(
                samples[i].Status,
                samples[i].CheckedAt,
                length > SystemHealthRules.SampleCoverage ? SystemHealthRules.SampleCoverage : length));
        }

        return spans;
    }
}