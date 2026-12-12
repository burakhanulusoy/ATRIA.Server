using ATRIA.Application.Constants;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Leaves.Helpers;

// İzin bilgilerini Türkçe, okunur metne çevirir (e-postalar; ileride Excel ve PDF).
// Tek yerde: "15 Mart 2027" biçimi bir gün değişirse her yerde birlikte değişir.
public static class LeaveFormatter
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private const string DateFormat = "d MMMM yyyy";   // 15 Mart 2027

    // Tek gün:   "15 Mart 2027"   |   yarım gün: "15 Mart 2027 (sabah)"
    // Aralık:    "15 Mart 2027 – 19 Mart 2027"
    public static string FormatDates(DateOnly startDate, DateOnly endDate, HalfDayPart? halfDay)
    {
        string start = startDate.ToString(DateFormat, Turkish);

        if (startDate == endDate)
        {
            if (halfDay.HasValue)
            {
                return $"{start} ({DisplayNames.ForHalfDay(halfDay.Value).ToLower(Turkish)})";
            }

            return start;
        }

        return $"{start} – {endDate.ToString(DateFormat, Turkish)}";
    }

    // 5 → "5 iş günü", 0,5 → "0,5 iş günü" (Türkçe ondalık virgül)
    public static string FormatDays(decimal days)
    {
        return $"{days.ToString("0.#", Turkish)} iş günü";
    }
}