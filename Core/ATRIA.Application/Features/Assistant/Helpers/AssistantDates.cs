using System.Globalization;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Asistan'ın metinlerindeki tarihler. Aylar sabit olduğu için ekleri tek tek yazmak yeter.
public static class AssistantDates
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "25 Aralık Cuma"
    public static string DayName(DateOnly date)
    {
        return date.ToString("d MMMM dddd", Turkish);
    }

    // "3 Aralık 2026"
    public static string WithYear(DateOnly date)
    {
        return date.ToString("d MMMM yyyy", Turkish);
    }

    // "1 Ocak'a"
    public static string Until(DateOnly date)
    {
        return $"{DayAndMonth(date)}'{(date.Month is 9 or 10 ? "e" : "a")}";
    }

    // "1 Ocak'ta"
    public static string On(DateOnly date)
    {
        return $"{DayAndMonth(date)}'{LocativeSuffix(date.Month)}";
    }

    // "21–25 Aralık", "30 Aralık – 4 Ocak"; tek günse "25 Aralık"
    public static string Range(DateOnly start, DateOnly end)
    {
        if (start == end)
        {
            return DayAndMonth(start);
        }

        return start.Month == end.Month && start.Year == end.Year
            ? $"{start.Day}–{DayAndMonth(end)}"
            : $"{DayAndMonth(start)} – {DayAndMonth(end)}";
    }

    // "dün bitmeliydi", "21 Aralık'ta bitmeliydi"
    public static string Overdue(DateOnly dueDate, DateOnly today)
    {
        return dueDate == today.AddDays(-1) ? "dün bitmeliydi" : $"{On(dueDate)} bitmeliydi";
    }

    // "3 Aralık"
    public static string DayAndMonth(DateOnly date)
    {
        return date.ToString("d MMMM", Turkish);
    }

    private static string LocativeSuffix(int month)
    {
        switch (month)
        {
            case 4:
            case 6:
            case 7:
            case 11:
                return "da";   // Nisan, Haziran, Temmuz, Kasım
            case 9:
            case 10:
                return "de";   // Eylül, Ekim
            default:
                return "ta";
        }
    }
}