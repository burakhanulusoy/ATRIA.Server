namespace ATRIA.Application.Constants;

// Dosya sınırları (proje kararı: belge 20 MB, fotoğraf 10 MB). Validator'lar ve handler'lar buradan okur.
public static class FileLimits
{
    public const long MaxDocumentSizeBytes = 20 * 1024 * 1024;   // 20 MB
    public const long MaxImageSizeBytes = 10 * 1024 * 1024;      // 10 MB

    // Özlük belgelerinde kabul edilen türler ("PDF, JPG, PNG")
    public static readonly string[] AllowedDocumentContentTypes = ["application/pdf", "image/jpeg", "image/png"];

    // Profil fotoğrafı ve logo ("JPG veya PNG"; logoda SVG de var)
    public static readonly string[] AllowedPhotoContentTypes = ["image/jpeg", "image/png"];
    public static readonly string[] AllowedLogoContentTypes = ["image/jpeg", "image/png", "image/svg+xml"];

    // İmzalı linklerin geçerlilik süreleri
    public static readonly TimeSpan DocumentLinkLifetime = TimeSpan.FromMinutes(5);   // Özlük belgesi: kısa
    public static readonly TimeSpan PhotoLinkLifetime = TimeSpan.FromHours(2);        // Profil fotoğrafı: ekranda uzun süre görünür
                                                                                      // ---------- SOHBET DOSYALARI ----------
    public const long MaxChatAttachmentSizeBytes = 100L * 1024 * 1024;     // 100 MB
    public const int MaxAttachmentsPerMessage = 10;
    public static readonly TimeSpan ChatUploadUrlLifetime = TimeSpan.FromMinutes(10);   // Yükleme adresi
    public static readonly TimeSpan ChatLinkLifetime = TimeSpan.FromHours(1);           // Görüntüleme/indirme bağlantısı
}