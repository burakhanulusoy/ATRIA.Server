using ATRIA.Application.Features.SecurityMonitoring.Helpers;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// Saldırı e-postalarının sınırı: aynı saldırı için saatte bir, hepsi için saatte en fazla 5
// (birçok adresten gelen saldırı posta kutusunu ve SMTP hesabını doldurmasın; hepsi panelde zaten görünür).
// Singleton, bellekte: uygulama yeniden başlarsa en kötü ihtimalle bir e-posta fazla gider.
public class SecurityAlertThrottle
{
    private readonly object gate = new();
    private readonly Dictionary<string, DateTime> sentAtByKey = [];

    public bool TryTake(string key, DateTime nowUtc)
    {
        lock (gate)
        {
            foreach (string oldKey in sentAtByKey.Where(s => nowUtc - s.Value >= SecurityRules.EmailWindow).Select(s => s.Key).ToList())
            {
                sentAtByKey.Remove(oldKey);
            }

            if (sentAtByKey.Count >= SecurityRules.MaxEmailsPerWindow || sentAtByKey.ContainsKey(key))
            {
                return false;
            }

            sentAtByKey[key] = nowUtc;
            return true;
        }
    }
}