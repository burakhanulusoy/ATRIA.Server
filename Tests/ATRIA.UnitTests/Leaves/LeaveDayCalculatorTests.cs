using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.UnitTests.Leaves;

// İzin kaç iş günü tutar? Hafta sonu ve tatil sayılmaz, arife yarım gündür.
// Takvim: 21 Aralık 2026 pazartesi, 25 Aralık cuma, 26-27 Aralık hafta sonu.
public class LeaveDayCalculatorTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);
    private static readonly DateOnly Wednesday = new(2026, 12, 23);
    private static readonly DateOnly Friday = new(2026, 12, 25);
    private static readonly DateOnly Saturday = new(2026, 12, 26);
    private static readonly DateOnly NextMonday = new(2026, 12, 28);

    [Fact]
    public void FullWeek_CountsFiveDays()
    {
        decimal days = LeaveDayCalculator.Calculate(Monday, Friday, null, NoHolidays());

        Assert.Equal(5m, days);
    }

    [Fact]
    public void Weekend_IsNotCounted()
    {
        // Cumadan pazartesiye: 4 takvim günü ama sadece cuma ve pazartesi iş günü
        decimal days = LeaveDayCalculator.Calculate(Friday, NextMonday, null, NoHolidays());

        Assert.Equal(2m, days);
    }

    [Fact]
    public void PublicHoliday_IsNotCounted()
    {
        decimal days = LeaveDayCalculator.Calculate(Monday, Friday, null, HolidayOn(Wednesday, isHalfDay: false));

        Assert.Equal(4m, days);
    }

    [Fact]
    public void HolidayEve_CountsAsHalf()
    {
        // Arife: sabah çalışılıyor, o gün izinden yarım gün düşer
        decimal days = LeaveDayCalculator.Calculate(Monday, Friday, null, HolidayOn(Wednesday, isHalfDay: true));

        Assert.Equal(4.5m, days);
    }

    [Theory]
    [InlineData(HalfDayPart.Morning)]
    [InlineData(HalfDayPart.Afternoon)]
    public void HalfDayLeave_CountsAsHalf(HalfDayPart part)
    {
        decimal days = LeaveDayCalculator.Calculate(Monday, Monday, part, NoHolidays());

        Assert.Equal(0.5m, days);
    }

    [Theory]
    [InlineData(HalfDayPart.Morning, 0.5)]
    [InlineData(HalfDayPart.Afternoon, 0.0)]   // Arifenin öğleden sonrası zaten tatil
    public void HalfDayLeaveOnHolidayEve_CountsOnlyMorning(HalfDayPart part, double expected)
    {
        decimal days = LeaveDayCalculator.Calculate(Wednesday, Wednesday, part, HolidayOn(Wednesday, isHalfDay: true));

        Assert.Equal((decimal)expected, days);
    }

    [Fact]
    public void HalfDayLeaveOnWeekend_CountsZero()
    {
        decimal days = LeaveDayCalculator.Calculate(Saturday, Saturday, HalfDayPart.Morning, NoHolidays());

        Assert.Equal(0m, days);
    }

    private static Dictionary<DateOnly, CompanyHoliday> NoHolidays()
    {
        return [];
    }

    private static Dictionary<DateOnly, CompanyHoliday> HolidayOn(DateOnly date, bool isHalfDay)
    {
        return new Dictionary<DateOnly, CompanyHoliday>
        {
            [date] = new CompanyHoliday { Date = date, Name = "Deneme tatili", IsHalfDay = isHalfDay }
        };
    }
}