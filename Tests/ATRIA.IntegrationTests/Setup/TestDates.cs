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
}