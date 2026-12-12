using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Helpers;

// İzin gün hesabı TEK yerde. Veritabanına dokunmaz: tatiller dışarıdan verilir (test etmesi kolay).
public static class LeaveDayCalculator
{
    // Tarih aralığındaki iş günü toplamı. halfDay doluysa (tek gün) yarım gün hesaplanır.
    public static decimal Calculate(DateOnly start, DateOnly end, HalfDayPart? halfDay, IReadOnlyDictionary<DateOnly, CompanyHoliday> holidays)
    {
        if (halfDay.HasValue)
        {
            return CalculateHalfDay(start, halfDay.Value, holidays);
        }

        decimal total = 0;
        for (DateOnly day = start; day <= end; day = day.AddDays(1))
        {
            total += GetWorkValue(day, holidays);
        }

        return total;
    }

    // Bir günün iş değeri: 1 normal gün, 0,5 arife (sabah çalışılır), 0 hafta sonu ya da tatil
    public static decimal GetWorkValue(DateOnly day, IReadOnlyDictionary<DateOnly, CompanyHoliday> holidays)
    {
        if (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday)
        {
            return 0;
        }

        if (holidays.TryGetValue(day, out CompanyHoliday? holiday))
        {
            return holiday.IsHalfDay ? 0.5m : 0;
        }

        return 1;
    }

    private static decimal CalculateHalfDay(DateOnly day, HalfDayPart part, IReadOnlyDictionary<DateOnly, CompanyHoliday> holidays)
    {
        decimal value = GetWorkValue(day, holidays);

        // Arife: öğleden sonra zaten tatil, sadece sabah izni anlamlı
        if (value == 0.5m)
        {
            return part == HalfDayPart.Morning ? 0.5m : 0;
        }

        // Normal günde yarım gün = 0,5; tatil ya da hafta sonunda 0
        return value == 1 ? 0.5m : 0;
    }
}