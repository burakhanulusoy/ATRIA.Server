using ATRIA.Application.Constants;

namespace ATRIA.IntegrationTests.Setup;

public static class TestDates
{
    // Gelecek pazartesi: testler hangi gün çalışırsa çalışsın hem ileri bir tarih hem iş günü
    public static DateOnly NextMonday()
    {
        DateOnly day = AppTimeZone.TodayInTurkey().AddDays(1);
        while (day.DayOfWeek != DayOfWeek.Monday)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    // Gelecek yıl bu ayın ilk pazartesisi. Yıllık izin yılı aşamaz; uzun izin denemeleri aralık ayında da aynı çalışsın diye.
    public static DateOnly MondayOfNextYear(int month)
    {
        var day = new DateOnly(AppTimeZone.TodayInTurkey().Year + 1, month, 1);
        while (day.DayOfWeek != DayOfWeek.Monday)
        {
            day = day.AddDays(1);
        }

        return day;
    }
}