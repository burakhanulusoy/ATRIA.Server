using ATRIA.Application.Constants;
using ATRIA.Application.Features.Ai.Helpers;

namespace ATRIA.Application.Features.Ai.Models;

// Masraf sayfasının ayı ve karşılaştırıldığı dönem. Süren ay, geçen ayın AYNI günleriyle karşılaştırılır (1-22 Aralık, 1-22 Kasım);
// geçmiş bir ay, önceki ayın tamamıyla.
public record AiCostPeriod(DateOnly Month, bool IsCurrent, DateOnly LastDay)
{
    public DateOnly PreviousFrom
    {
        get { return Month.AddMonths(-1); }
    }

    public DateOnly PreviousTo
    {
        get
        {
            DateOnly previousMonthEnd = Month.AddDays(-1);
            DateOnly sameDay = PreviousFrom.AddDays(LastDay.Day - 1);
            return IsCurrent && sameDay < previousMonthEnd ? sameDay : previousMonthEnd;
        }
    }

    public int DaysInMonth
    {
        get { return DateTime.DaysInMonth(Month.Year, Month.Month); }
    }

    // month: ayın herhangi bir günü; boşsa bu ay
    public static AiCostPeriod Resolve(DateOnly? month)
    {
        DateOnly current = AiMonth.Current();
        DateOnly first = month is DateOnly day ? new DateOnly(day.Year, day.Month, 1) : current;
        bool isCurrent = first == current;

        return new AiCostPeriod(first, isCurrent, isCurrent ? AppTimeZone.TodayInTurkey() : first.AddMonths(1).AddDays(-1));
    }
}