namespace ATRIA.Application.Features.Companies.Results;

public enum SubscriptionNoticeKind
{
    Expiring = 1,   // Bitişe 7 gün ya da daha az: sadece müdür görür
    Grace = 2       // Süresi doldu, ek süre: herkes görür
}

// Giriş cevabındaki abonelik uyarısı (LoginResult.Subscription). Angular üstte uyarı bandı olarak gösterir; yoksa null.
public record SubscriptionNotice(
    SubscriptionNoticeKind Kind,
    DateOnly EndDate,
    int DaysLeft,
    DateOnly SuspendsOn,
    string Message);