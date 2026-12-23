using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Helpers;

// Şirketlerin yapay zekâ durumunun metinleri ("siz" dili)
public static class CompanyAiTexts
{
    public const string AlreadyEnabled = "Bu şirkette yapay zekâ zaten açık.";
    public const string NotEnabled = "Bu şirkette yapay zekâ açık değil.";
    public const string AlreadyPaused = "Bu şirketin yapay zekâsı zaten durdurulmuş.";
    public const string NotPaused = "Bu şirketin yapay zekâsı durdurulmuş değil.";
    public const string AllAlreadyPaused = "Yapay zekâ zaten bütün şirketlerde kapalı.";
    public const string AllNotPaused = "Yapay zekâ bütün şirketlerde durdurulmuş değil.";

    public const string ManagerOnly = "Yapay zekâ ayarlarını sadece müdür görebilir ve değiştirebilir.";
    public const string NotOpenedByAtria = "Şirketinizde yapay zekâ henüz açılmadı. Kullanmak için Atria desteğe yazın.";
    public const string NoticeChanged = "Bu yazı güncellendi. Sayfayı yenileyip yeni hâlini okuyun.";
    public const string UseTurnOff = "Yapay zekâ açık. Kapatmak için “Kapat” düğmesini kullanın.";
    public const string AlreadyClosed = "Yapay zekâ şirketinizde zaten kapalı.";
    public const string ExtraTooEarly = "Ek kullanım, bu ayki hakkınızın %80'i dolunca istenebilir.";
    public const string ExtraAlreadyRequested = "Ek kullanım isteğiniz bize ulaştı. Cevabı Destek sayfasından takip edebilirsiniz.";

    public static string ForStatus(CompanyAiStatus status, AiConsentDecision? decision)
    {
        switch (status)
        {
            case CompanyAiStatus.NotEnabled: return "Kapalı";
            case CompanyAiStatus.AwaitingManager: return "Müdür onayı bekliyor";
            case CompanyAiStatus.ClosedByManager: return decision == AiConsentDecision.TurnedOff ? "Müdür kapattı" : "Müdür istemedi";
            case CompanyAiStatus.PausedForAll: return "Hepsi durduruldu";
            case CompanyAiStatus.PausedByOwner: return "Durduruldu";
            case CompanyAiStatus.LimitReached: return "Sınır doldu";
            default: return "Açık";
        }
    }
}