using ATRIA.Application.Constants;

namespace ATRIA.Application.Features.Reports.Helpers;

// İzin defterinin yılı: boşsa bu yıl; gelecek yıl ve çok eski yıllar 400.
// Kişinin Atria'ya eklendiği yıldan öncesi (devir zinciri o yıldan başlar) handler'da ayrıca kontrol edilir.
public static class LedgerYear
{
    private const int MinYear = 2000;

    public static string? TryResolve(int? requested, out int year)
    {
        int currentYear = AppTimeZone.TodayInTurkey().Year;
        year = requested ?? currentYear;

        if (year > currentYear)
        {
            return "Gelecek yılın izin defteri alınamaz.";
        }

        return year < MinYear ? "Geçersiz yıl." : null;
    }

    // Kişinin defteri bu yıl için var mı? (Atria'ya eklendiği yıldan itibaren)
    public static bool HasLedger(DateTime createdAtUtc, int year)
    {
        return AppTimeZone.ToTurkeyTime(createdAtUtc).Year <= year;
    }
}