using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Helpers;

// İzin modülünün ortak kuralları TEK yerde
public static class LeaveRules
{
    private static readonly TimeZoneInfo TurkeyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // ---------- BELGE ----------
    public const long MaxDocumentSizeBytes = 10L * 1024 * 1024;   // 10 MB
    private static readonly HashSet<string> DocumentTypes = ["application/pdf", "image/jpeg", "image/png"];

    // "Bugün" Türkiye saatine göre. UTC kullanılsaydı gece 00:00-03:00 arasında hâlâ dünü gösterirdi.
    public static DateOnly TodayInTurkey()
    {
        DateTime turkeyNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TurkeyTimeZone);
        return DateOnly.FromDateTime(turkeyNow);
    }

    // Onay bekleyen mi? (yönetici ya da İK adımında)
    public static bool IsPending(LeaveStatus status)
    {
        return status == LeaveStatus.PendingManager || status == LeaveStatus.PendingHumanResources;
    }

    // Yıllık üst sınırı olan türler: bir takvim yılını aşamaz
    public static bool HasYearlyLimit(LeaveType type)
    {
        return type == LeaveType.Annual || type == LeaveType.Excuse;
    }

    // Yarım gün sadece bu türlerde
    public static bool AllowsHalfDay(LeaveType type)
    {
        return type == LeaveType.Annual || type == LeaveType.Excuse;
    }

    // Belge olarak sadece PDF, JPG, PNG
    public static bool IsAllowedDocumentType(string contentType)
    {
        return DocumentTypes.Contains(contentType);
    }
}