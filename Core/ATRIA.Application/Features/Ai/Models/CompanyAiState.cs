using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Ai.Models;

// Bir şirkette yapay zekâ şu an çalışıyor mu, çalışmıyorsa neden? Sıra önem sırasıdır.
public enum CompanyAiStatus
{
    NotEnabled = 1,        // Uygulama sahibi henüz açmadı
    AwaitingManager = 2,   // Açıldı, müdür yazıyı henüz cevaplamadı (ya da yazı değişti)
    ClosedByManager = 3,   // Müdür "Şimdi değil" dedi ya da sonradan kapattı
    PausedForAll = 4,      // Uygulama sahibi hepsini durdurdu
    PausedByOwner = 5,     // Uygulama sahibi bu şirketi durdurdu
    LimitReached = 6,      // Aylık hak doldu
    Active = 7
}

public record CompanyAiState(
    Company Company,
    CompanyAiSetting? Setting,
    AiConsent? Consent,             // En son karar; hiç karar yoksa boş
    CompanyAiStatus Status,
    decimal SpentUsd,               // Bu ay
    decimal BaseLimitUsd,           // Şirkete özel sınır ya da paketin sınırı
    decimal ExtraUsd,               // Bu ayki ek hak
        DateOnly RenewsOn,              // Gelecek ayın ilk günü
    int CommonDailyQuestionLimit)   // Bütün şirketlerdeki kişi başı günlük soru



{
    // Uyarı ve "Ek kullanım iste" bu yüzdede başlar
    public const int WarningPercent = 80;

    // Bu şirkette bir kişi günde kaç soru sorabilir?
    public int DailyQuestionLimit
    {
        get { return Setting?.CustomDailyQuestionLimit ?? CommonDailyQuestionLimit; }
    }

    public decimal LimitUsd
    {
        get { return BaseLimitUsd + ExtraUsd; }
    }

    // Aşağı yuvarlanır: %79,9 "%80 doldu" görünmesin
    public int PercentUsed
    {
        get { return LimitUsd <= 0 ? 100 : (int)Math.Floor(SpentUsd / LimitUsd * 100); }
    }
}