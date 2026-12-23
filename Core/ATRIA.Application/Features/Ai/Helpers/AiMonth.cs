using ATRIA.Application.Constants;

namespace ATRIA.Application.Features.Ai.Helpers;

// Yapay zekâ hakkının ayı: Türkiye takvimine göre ayın ilk gününden ilk gününe
public static class AiMonth
{
    public static DateOnly Current()
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        return new DateOnly(today.Year, today.Month, 1);
    }

    public static DateTime StartUtc(DateOnly month)
    {
        return AppTimeZone.TurkeyDayStartUtc(month);
    }
}