namespace ATRIA.Application.Features.Support.Helpers;

// Destek taleplerinin bütün sınırları tek yerde. Kararlar: proje notları, "Destek talepleri kararları (22 Aralık 2026)".
public static class SupportRules
{
    public const string AtriaName = "Atria Destek";   // Müşterinin gördüğü ad

    public const int TitleMaxLength = 120;
    public const int DescriptionMinLength = 20;
    public const int ContentMaxLength = 5000;         // Düz metin üzerinden
    public const int MaxOpenTickets = 20;             // Şirket başına, çözülmemiş
    public const int PageSize = 20;

    public const int MaxFilesPerMessage = 5;
    public const long MaxFileSizeBytes = 10L * 1024 * 1024;   // 10 MB
    private static readonly string[] AllowedContentTypes = ["image/png", "image/jpeg", "image/webp", "application/pdf"];

    // Çözüldükten sonra bu süre içinde yazılırsa talep yeniden açılır, sonra kapanır
    public static readonly TimeSpan ReopenWindow = TimeSpan.FromDays(7);

    public static bool IsAllowedFile(string? contentType)
    {
        return contentType is not null && AllowedContentTypes.Contains(contentType);
    }
}