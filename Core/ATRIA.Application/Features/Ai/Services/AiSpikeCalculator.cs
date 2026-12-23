using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;

namespace ATRIA.Application.Features.Ai.Services;

public record AiSpike(decimal TodayUsd, decimal AverageUsd);

// "Harcama birden arttı": şirket bugün normal gününün en az 3 katını harcadı. E-posta ve masraf sayfası aynı hesabı kullanır.
public class AiSpikeCalculator(IAiUsageStore usageStore)
{
    private const int Multiplier = 3;
    private const decimal MinimumUsd = 1;     // Birkaç sentlik artış için uyarı çıkmasın
    private const int CompareDays = 14;
    private const int MinimumDays = 3;        // Yeni şirketin "normali" henüz belli değil

    // Artış yoksa null
    public async Task<AiSpike?> FindAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime todayStart = AppTimeZone.TurkeyDayStartUtc(today);
        decimal spentToday = await usageStore.GetTotalAsync(companyId, todayStart, cancellationToken);
        if (spentToday < MinimumUsd)
        {
            return null;
        }

        // Harcama olmayan günler (hafta sonu) ortalamayı düşürmesin diye sayılmaz
        DateTime compareStart = AppTimeZone.TurkeyDayStartUtc(today.AddDays(-CompareDays));
        (decimal total, int dayCount) = await usageStore.GetSpentDaysAsync(companyId, compareStart, todayStart, cancellationToken);
        if (dayCount < MinimumDays)
        {
            return null;
        }

        decimal average = total / dayCount;
        return spentToday >= average * Multiplier ? new AiSpike(spentToday, average) : null;
    }
}