using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Helpers;

// Yapay zekâ ayarları ekranının ve e-postalarının metinleri (yönetim paneli "siz" diliyle)
public static class AiTexts
{
    public const string TestModeKeyName = "Test modu";
    public const string UnknownJob = "Böyle bir yapay zekâ işi yok.";
    public const string PendingKeyExpired = "Anahtarı onaylama süresi doldu. Anahtarı yeniden ekleyin.";
    public const string DuplicateKeyName = "Bu adda bir anahtar zaten var. Başka bir ad yazın.";
    public const string SameKey = "Bu anahtar zaten kullanılıyor.";
    public const string NoPreviousModel = "Dönülecek önceki bir model yok.";
    public const string UnknownFallback = "Bu yedek modelin fiyatı bilinmiyor. Listeden seçin.";
    public const string SameFallback = "Yedek model, ana modelden farklı olmalı.";
    public const string FallbackNotAllowed = "Bu işin yedek modeli olmaz.";

    public static string JobName(AiJob job)
    {
        switch (job)
        {
            case AiJob.Transcription: return "Sesi yazıya çevirme";
            case AiJob.Summary: return "Toplantı özeti";
            case AiJob.Assistant: return "Asistan soruları";
            case AiJob.Search: return "Toplantılarda arama";
            default: return job.ToString();
        }
    }

    public static string JobDescription(AiJob job)
    {
        switch (job)
        {
            case AiJob.Transcription: return "Toplantıda konuşulanlar";
            case AiJob.Summary: return "Kısa özet, kararlar, konular";
            case AiJob.Assistant: return "Toplantılar hakkında sorulanlar";
            case AiJob.Search: return "Değişirse özetler yeniden hazırlanır";
            default: return string.Empty;
        }
    }

    public static string PriceUnit(AiJob job)
    {
        return job == AiJob.Transcription ? "dakika başına" : "1 milyon kelime parçası";
    }

    // Ekrandaki hata: ne oldu ve ne yapılacak
    public static string ForFailure(AiFailureKind kind, string? model)
    {
        switch (kind)
        {
            case AiFailureKind.NoKey:
                return "Henüz API anahtarı yok. Önce anahtar ekleyin.";
            case AiFailureKind.InvalidKey:
                return "OpenAI bu anahtarı kabul etmedi. Eksik kopyalanmış ya da silinmiş olabilir.";
            case AiFailureKind.NoBalance:
                return "Anahtar doğru ama OpenAI hesabında bakiye yok. OpenAI hesabınıza bakiye yükleyin.";
            case AiFailureKind.NoPermission:
                return $"Anahtarın {model} modeline izni yok. OpenAI hesabınızda bu modele izin verin ya da başka model seçin.";
            case AiFailureKind.ModelNotFound:
                return "Bu adda bir model yok. Adı OpenAI sayfasındaki gibi, harfi harfine yazın.";
            case AiFailureKind.Busy:
                return "OpenAI şu an çok yoğun. Biraz sonra tekrar deneyin.";
            case AiFailureKind.Unavailable:
                return "OpenAI'a şu an ulaşılamıyor. Anahtarınız yanlış olmayabilir, biraz sonra tekrar deneyin.";
            case AiFailureKind.Rejected:
                return $"OpenAI {model} modelini bu iş için kabul etmedi. Bu işe uygun bir model seçin.";
            case AiFailureKind.CompanyClosed:
                return "Bu şirkette yapay zekâ şu an kapalı.";
            case AiFailureKind.LimitReached:
                return "Şirketin bu ayki yapay zekâ hakkı doldu.";
            default:
                return "Yapay zekânın cevabı okunamadı. Tekrar deneyin.";
        }
    }
}