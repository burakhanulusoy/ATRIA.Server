using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Helpers;

// Şirketler listesindeki durum rozeti (veritabanında tutulmaz, her istekte hesaplanır)
public enum CompanyDisplayStatus
{
    Setup = 1,       // Müdür giriş yapmadı (Kurulumda)
    Active = 2,      // Aktif, ücretli paket
    Trial = 3,       // Deneme
    Expiring = 4,    // Bitişe 7 gün ya da daha az
    InGrace = 5,     // Süresi doldu, ek süredeyiz
    Suspended = 6    // Askıya alındı
}

// Durum süzgeci (liste ekranındaki "Durum" seçimi). Bitiyor = Expiring + InGrace.
public enum CompanyListFilter
{
    All = 0,
    Active = 1,
    Trial = 2,
    Expiring = 3,
    Suspended = 4,
    Setup = 5
}

public record CompanyState(CompanyDisplayStatus Status, string Label, int DaysLeft, DateOnly? SuspendsOn);

// Rozet, süzgeç ve "dikkat isteyen" kuralları tek yerde: liste, ayrıntı ve özet kartları aynı sonucu verir
public static class CompanyStateCalculator
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static CompanyState Describe(CompanyStatus status, SubscriptionPlan plan, DateOnly endDate, DateOnly today)
    {
        int daysLeft = SubscriptionRules.DaysLeft(endDate, today);

        if (status == CompanyStatus.Suspended)
        {
            return new CompanyState(CompanyDisplayStatus.Suspended, "Askıya alındı", daysLeft, null);
        }

        // Kurulumdaki şirket bitişe yaklaşsa da önce "müdür giriş yapmadı" görünür (dikkat isteyende ayrıca sayılır)
        if (status == CompanyStatus.Setup)
        {
            return new CompanyState(CompanyDisplayStatus.Setup, "Müdür giriş yapmadı", daysLeft, null);
        }

        if (daysLeft < 0)
        {
            DateOnly suspendsOn = SubscriptionRules.SuspendsOn(endDate);
            int daysToSuspension = suspendsOn.DayNumber - today.DayNumber;
            return new CompanyState(CompanyDisplayStatus.InGrace,
                $"Süresi doldu, {daysToSuspension} gün içinde askıya alınacak", daysLeft, suspendsOn);
        }

        string subject = plan == SubscriptionPlan.Trial ? "Deneme" : "Abonelik";
        if (daysLeft <= SubscriptionRules.FirstWarningDays)
        {
            string when = daysLeft == 0 ? "bugün bitiyor" : $"{daysLeft} günde bitiyor";
            return new CompanyState(CompanyDisplayStatus.Expiring, $"{subject} {when}", daysLeft, SubscriptionRules.SuspendsOn(endDate));
        }

        return plan == SubscriptionPlan.Trial
            ? new CompanyState(CompanyDisplayStatus.Trial, "Deneme", daysLeft, null)
            : new CompanyState(CompanyDisplayStatus.Active, "Aktif", daysLeft, null);
    }

    // Müdür hesabını güvenliğe aldıysa listede ve ayrıntıda bu yazar (askıdaki şirkette askı yazısı kalır)
    public static string StatusText(CompanyState state, bool managerSecured)
    {
        return managerSecured && state.Status != CompanyDisplayStatus.Suspended ? "Müdür güvenliğe alındı" : state.Label;
    }

    public static bool Matches(CompanyDisplayStatus status, CompanyListFilter filter)
    {
        switch (filter)
        {
            case CompanyListFilter.Active: return status == CompanyDisplayStatus.Active;
            case CompanyListFilter.Trial: return status == CompanyDisplayStatus.Trial;
            case CompanyListFilter.Expiring: return status is CompanyDisplayStatus.Expiring or CompanyDisplayStatus.InGrace;
            case CompanyListFilter.Suspended: return status == CompanyDisplayStatus.Suspended;
            case CompanyListFilter.Setup: return status == CompanyDisplayStatus.Setup;
            default: return true;
        }
    }

    // Dikkat isteyen: askıda, bitişe 7 gün ya da daha az (ek süre dahil), 3 günden uzun Kurulumda, koltukların yüzde 90'ı dolu
    public static bool NeedsAttention(CompanyState state, DateTime createdAtUtc, int seatCount, int userLimit, DateTime nowUtc)
    {
        if (state.Status == CompanyDisplayStatus.Suspended)
        {
            return true;
        }

        if (state.DaysLeft <= SubscriptionRules.FirstWarningDays)
        {
            return true;
        }

        if (state.Status == CompanyDisplayStatus.Setup && createdAtUtc < nowUtc.AddDays(-SubscriptionRules.StaleSetupDays))
        {
            return true;
        }

        return userLimit > 0 && seatCount * 100 >= userLimit * SubscriptionRules.SeatWarningPercent;
    }

    // Aramada büyük-küçük harf Türkçe kurala göre: "nova" "NOV-8862"yi de bulur
    public static bool ContainsTurkish(string? text, string search)
    {
        return text is not null && text.ToLower(Turkish).Contains(search, StringComparison.Ordinal);
    }

    public static string NormalizeSearch(string search)
    {
        return search.Trim().ToLower(Turkish);
    }
}