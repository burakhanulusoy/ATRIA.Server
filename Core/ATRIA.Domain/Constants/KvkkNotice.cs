using ATRIA.Domain.Entities;

namespace ATRIA.Domain.Constants;

// KVKK aydınlatma metninin SÜRÜMÜ. Metin değişince bu sayı bir artırılır; herkes bir sonraki girişte yeni metni
// görür ve "Okudum, onaylıyorum" diyene kadar sınırlı token alır (sadece ilk giriş uçlarına girebilir).
//   1: ilk metin
//   2: raporlar için aktiflik kaydı maddesi eklendi (15 Aralık 2026): mesai saatlerinde uygulamada aktif ve uzakta
//      geçen süre raporlanır. Bu bir aydınlatmadır, rıza değil (kayıt onaydan bağımsız tutulur).
// Metnin kendisi Angular'da; Angular aynı sürüm numarasıyla eşleşen metni gösterir.
public static class KvkkNotice
{
    public const int CurrentVersion = 2;

    // Kişi güncel metni onaylamış mı?
    public static bool IsAcceptedBy(AppUser user)
    {
        return user.KvkkAcceptedVersion >= CurrentVersion;
    }
}