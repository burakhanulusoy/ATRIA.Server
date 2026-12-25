using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Results;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// Saldırı uyarılarının sınırı. Singleton, bellekte: uygulama yeniden başlarsa en kötü ihtimalle bir uyarı fazla gider.
//   Uygulama sahibi (e-posta ve bildirim): aynı saldırı için saatte bir, hepsi için saatte en fazla 5
//     (birçok adresten gelen saldırı posta kutusunu ve SMTP hesabını doldurmasın; hepsi panelde zaten görünür).
//   Müdür (bildirim): şirketinde aynı tür saldırı için saatte bir. Her uyarı işlem kaydında zaten görünür.
public class SecurityAlertThrottle
{
    private readonly object gate = new();
    private readonly Dictionary<string, DateTime> ownerSentAt = [];
    private readonly Dictionary<(Guid CompanyId, SecurityAttentionKind Kind), DateTime> companySentAt = [];

    public bool TryTakeForOwner(string key, DateTime nowUtc)
    {
        lock (gate)
        {
            RemoveOld(ownerSentAt, nowUtc);
            return ownerSentAt.Count < SecurityRules.MaxEmailsPerWindow && ownerSentAt.TryAdd(key, nowUtc);
        }
    }

    public bool TryTakeForCompany(Guid companyId, SecurityAttentionKind kind, DateTime nowUtc)
    {
        lock (gate)
        {
            RemoveOld(companySentAt, nowUtc);
            return companySentAt.TryAdd((companyId, kind), nowUtc);
        }
    }

    private static void RemoveOld<TKey>(Dictionary<TKey, DateTime> sentAt, DateTime nowUtc) where TKey : notnull
    {
        foreach (TKey key in sentAt.Where(s => nowUtc - s.Value >= SecurityRules.EmailWindow).Select(s => s.Key).ToList())
        {
            sentAt.Remove(key);
        }
    }
}