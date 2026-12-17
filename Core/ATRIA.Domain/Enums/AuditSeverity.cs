namespace ATRIA.Domain.Enums;

// İşlem kaydının önemi. Sayılar sıralı: büyük olan daha önemli (bir kayıt önemi sadece yükseltebilir).
public enum AuditSeverity
{
    Info = 1,       // Bilgi: olağan yönetim işlemi
    Important = 2,  // Önemli: özel nitelikli veri, hesap kapatma, yetkisiz işlem denemesi
    Critical = 3    // Kritik: yoğun başarısız giriş, müdür hesabının kilitlenmesi
}