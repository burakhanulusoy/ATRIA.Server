using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bütün Atria için TEK satır: paketlerin aylık yapay zekâ sınırı (dolar) ve "Hepsini durdur".
// Satır yoksa aşağıdaki varsayılanlar geçerlidir. Sadece uygulama sahibi değiştirir.
public class AiLimitSettings : BaseEntity
{
    public decimal TrialLimitUsd { get; set; } = 5;
    public decimal StarterLimitUsd { get; set; } = 10;
    public decimal StandardLimitUsd { get; set; } = 25;
    public decimal EnterpriseLimitUsd { get; set; } = 100;

    // Dolunca sadece uygulama sahibine e-posta gider, şirketler durmaz
    public decimal TotalLimitUsd { get; set; } = 200;

    public int DailyQuestionLimit { get; set; } = 30;   // Kişi başına, Asistan'a toplantı sorusu

    public DateTime? AllPausedAt { get; set; }          // Doluysa hiçbir şirkette yapay zekâ çalışmaz (UTC)

    public decimal LimitFor(SubscriptionPlan plan)
    {
        switch (plan)
        {
            case SubscriptionPlan.Starter: return StarterLimitUsd;
            case SubscriptionPlan.Standard: return StandardLimitUsd;
            case SubscriptionPlan.Enterprise: return EnterpriseLimitUsd;
            default: return TrialLimitUsd;
        }
    }
}