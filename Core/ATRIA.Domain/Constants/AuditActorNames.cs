namespace ATRIA.Domain.Constants;

// Kişi olmayan "işlemi yapan"ların kayda yazılan adları (onaylı tasarımdaki metinler).
public static class AuditActorNames
{
    public const string System = "Atria (otomatik)";     // Gece işleri, otomatik kilitleme
    public const string Platform = "Atria";               // Uygulama sahibinin şirket adına yaptığı işlem (şirketi kurmak)
    public const string Anonymous = "Oturum açılmadı";   // Başarısız giriş denemesi
    public const string Unknown = "Bilinmeyen kullanıcı"; // Token'daki kullanıcı veritabanında bulunamazsa (olmaması gerekir)
}