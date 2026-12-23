using ATRIA.Application.Features.Ai.Results;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Ai.Helpers;

// Müdürün kabul ettiği yazı (onaylı AiConsent tasarımı). Sürümle AYNI yerde değişsin diye backend verir:
// değiştirirsen AiConsentNotice.CurrentVersion'ı da artır.
public static class AiConsentText
{
    public static AiConsentTextResult Current()
    {
        return new AiConsentTextResult(
            AiConsentNotice.CurrentVersion,
            "Yapay zekâ özelliklerini açalım mı?",
            "Atria toplantılarınızı not alıp özetleyebilir. Bunun için konuşmalar yurt dışındaki bir yapay zekâ servisine (OpenAI) gönderilir.",
            [
                new AiConsentBenefit("Toplantı biter, özeti hazır olur", "Alınan kararlar, konuşulan ve açık kalan konular"),
                new AiConsentBenefit("Geçmiş toplantılara soru sorulur", "“Bu konuda ne karar almıştık?” sorusuna kaynağıyla cevap")
            ],
            ["Kabul eden kişilerin sesi ve adı", "Toplantı özetleri", "Asistan'a sorulan toplantı soruları"],
            ["Özel mesajlar ve birebir aramalar", "Gizli toplantılar", "İzinler, raporlar, özlük dosyaları"],
            "Ses kaydı saklanmaz. Her çalışan kendi sesi için ayrıca kabul eder ve toplantı sırasında vazgeçebilir. "
                + "Siz de istediğiniz zaman Şirket yönetiminden kapatabilirsiniz.",
            "Adınız ve kabul tarihi kaydedilir.");
    }
}