using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Companies.Helpers;

// Abonelik süreleri TEK yerde (O2 kararları). Bitiş tarihi aboneliğin SON geçerli günüdür.
// Örnek: bitiş 10 Ocak → 3 ve 9 Ocak'ta uyarı e-postası, 11-17 Ocak ek süre (uyarı bandı), 18 Ocak gecesi otomatik askı.
public static class SubscriptionRules
{
    public const int TrialDays = 30;          // Deneme paketi: kurulduğu gün + 30 gün
    public const int FirstWarningDays = 7;    // Bitişe 7 gün kala ilk e-posta
    public const int LastWarningDays = 1;     // Bitişe 1 gün kala son e-posta
    public const int GraceDays = 6;           // Bitişten sonraki ek süre
    public const int StaleSetupDays = 3;      // Bu kadar gündür Kurulumda olan şirket "dikkat isteyen"
    public const int SeatWarningPercent = 90; // Koltukların yüzde 90'ı doluysa "dikkat isteyen"

    // Bitişe kalan gün: bugün bitiyorsa 0, dün bittiyse -1
    public static int DaysLeft(DateOnly endDate, DateOnly today)
    {
        return endDate.DayNumber - today.DayNumber;
    }

    // Ek süre bitince askıya alınacağı gün (gece işi o gün çalışınca askıya alır)
    public static DateOnly SuspendsOn(DateOnly endDate)
    {
        return endDate.AddDays(GraceDays + 1);
    }

    // Ek süre de bitti mi? (Askıdan çıkarmak için önce bitiş ileri alınmalı)
    public static bool IsPastGrace(DateOnly endDate, DateOnly today)
    {
        return today >= SuspendsOn(endDate);
    }

    // Bugün gönderilmesi gereken uyarı: 7 (ilk), 1 (son) ya da null. Gece işi bir gün çalışmazsa ertesi gün yine gönderir.
    // Bu bitiş tarihi için o uyarı (ya da daha yenisi) gittiyse tekrar gönderilmez.
    public static int? DueWarning(Company company, DateOnly today)
    {
        int daysLeft = DaysLeft(company.SubscriptionEndDate, today);
        bool sentForThisEnd = company.ExpiryWarningEndDate == company.SubscriptionEndDate && company.ExpiryWarningDaysLeft is not null;

        if (daysLeft >= 0 && daysLeft <= LastWarningDays)
        {
            bool lastSent = sentForThisEnd && company.ExpiryWarningDaysLeft <= LastWarningDays;
            return lastSent ? null : LastWarningDays;
        }

        if (daysLeft > LastWarningDays && daysLeft <= FirstWarningDays)
        {
            return sentForThisEnd ? null : FirstWarningDays;
        }

        return null;
    }
}