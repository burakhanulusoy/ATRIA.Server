namespace ATRIA.Domain.Enums;

// Uygulama sahibine giden yapay zekâ harcama uyarısı. Veritabanında metin olarak tutulur.
public enum AiLimitAlertKind
{
    EightyPercent = 1,       // Şirket aylık sınırının %80'ine geldi
    LimitReached = 2,        // Sınır doldu, şirketin yapay zekâsı durdu
    SpendingSpike = 3,       // Bir günde normalinin 3 katı harcandı
    TotalLimitReached = 4    // Bütün şirketlerin toplam sınırı doldu (şirketler durmaz)
}