using ATRIA.Domain.Entities;

namespace ATRIA.Domain.Constants;

// KVKK aydınlatma metninin SÜRÜMÜ. Metin değişince bu sayı bir artırılır; herkes bir sonraki girişte yeni metni
// görür ve "Okudum, onaylıyorum" diyene kadar sınırlı token alır (sadece ilk giriş uçlarına girebilir).
//   1: ilk metin
//   2: raporlar için aktiflik kaydı maddesi eklendi (15 Aralık 2026): mesai saatlerinde uygulamada aktif ve uzakta
//      geçen süre raporlanır. Bu bir aydınlatmadır, rıza değil (kayıt onaydan bağımsız tutulur).
//   3: işlem kaydı maddesi eklendi (17 Aralık 2026): yönetim işlemleri ve giriş denemeleri IP adresi ve cihaz
//      bilgisiyle kaydedilir, şirketin belirlediği süre kadar (varsayılan 24 ay) saklanır.
//   4: destek maddesi eklendi (23 Aralık 2026): Atria Destek'e yazılan mesajlar ve eklenen dosyalar şifreli saklanır,
//      talep kapandıktan 2 yıl sonra silinir.
//   5: yapay zekâ maddeleri eklendi (24 Aralık 2026): kabul eden kişinin toplantıdaki konuşması yurt dışındaki bir
//      yapay zekâ servisinde (OpenAI) yazıya çevrilir, ses saklanmaz, yazı özet çıkınca silinir, kabul kaydı 2 yıl
//      saklanır; Atria Asistan sohbeti şifreli saklanır, 90 gün sonra silinir.
//   6: Asistan maddesi eklendi (24 Aralık 2026): Asistan'a yazılanlar ve cevap için gereken toplantı özetleri yurt
//      dışındaki yapay zekâ servisine (OpenAI) gönderilir; T.C. kimlik, kart ve IBAN numaraları önce gizlenir.
//   7: mesaj saklama maddesi eklendi (25 Aralık 2026): mesajlar ve dosyaları şirketin belirlediği süre kadar (5-10 yıl)
//      saklanır, süre dolunca kalıcı silinir; dava ya da resmî inceleme varsa silme geçici olarak durdurulabilir.
// Metnin kendisi Angular'da; Angular aynı sürüm numarasıyla eşleşen metni gösterir.
public static class KvkkNotice
{
    public const int CurrentVersion = 7;
    // Kişi güncel metni onaylamış mı?
    public static bool IsAcceptedBy(AppUser user)
    {
        return user.KvkkAcceptedVersion >= CurrentVersion;
    }
}