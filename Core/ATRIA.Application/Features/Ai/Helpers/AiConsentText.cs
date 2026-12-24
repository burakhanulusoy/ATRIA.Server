using ATRIA.Application.Features.Ai.Results;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Ai.Helpers;

// Müdürün kabul ettiği yazı (onaylı AiConsent2 ve AiConsentUpdate tasarımları). Sürümle AYNI yerde değişsin diye
// backend verir: değiştirirsen AiConsentNotice.CurrentVersion'ı da artır.
public static class AiConsentText
{
    // acceptedVersion: müdürün daha önce kabul ettiği sürüm; hiç kabul etmediyse boş.
    // Eski sürümü kabul etmişse başlık ve giriş değişir, sonradan eklenen maddeler "Yeni" görünür.
    public static AiConsentTextResult For(int? acceptedVersion)
    {
        bool isUpdate = acceptedVersion < AiConsentNotice.CurrentVersion;
        bool isNewSinceV2 = acceptedVersion < 2;

        return new AiConsentTextResult(
            AiConsentNotice.CurrentVersion,
            isUpdate ? "Yapay zekâ yazısı değişti" : "Yapay zekâ özelliklerini açalım mı?",
            isUpdate
                ? "Asistan'a yeni özellikler geldi, bunun için iki bilgi daha yurt dışındaki yapay zekâ servisine (OpenAI) gönderilecek. "
                    + "Siz kabul edene kadar yapay zekâ özellikleri çalışmaz."
                : "Atria toplantılarınızı not alıp özetleyebilir. Bunun için konuşmalar yurt dışındaki bir yapay zekâ servisine (OpenAI) gönderilir.",
            [
                new AiConsentBenefit("Toplantı biter, özeti hazır olur", "Alınan kararlar, konuşulan ve açık kalan konular"),
                new AiConsentBenefit("Geçmiş toplantılara soru sorulur", "“Bu konuda ne karar almıştık?” sorusuna kaynağıyla cevap"),
                new AiConsentBenefit("Asistan yazılara yardım eder", "E-posta ve yazı düzeltme, çeviri, toplantıdan taslak", isNewSinceV2)
            ],
            [
                new AiConsentItem("Kabul eden kişilerin sesi ve adı"),
                new AiConsentItem("Toplantı özetleri"),
                new AiConsentItem("Toplantıda verilen görevlerin adı, kişisi ve tarihi", isNewSinceV2),
                new AiConsentItem("Asistan'a yazılan sorular ve metinler", isNewSinceV2)
            ],
            ["Özel mesajlar ve birebir aramalar", "Gizli toplantılar", "İzinler, raporlar, özlük dosyaları"],
            "Ses kaydı saklanmaz. Her çalışan kendi sesi için ayrıca kabul eder ve toplantı sırasında vazgeçebilir. "
                + "Asistan'a yazılan T.C. kimlik, kart ve IBAN numaraları gönderilmeden önce gizlenir. "
                + "İstediğiniz zaman Şirket yönetiminden kapatabilirsiniz.",
            "Adınız ve kabul tarihi kaydedilir.");
    }
}