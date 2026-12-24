using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Assistant.Helpers;

// "Bu hatırlatma bugün mü yazılır?" Sabah özeti sadece iş günlerinde gittiği için hafta sonuna ya da tatile
// denk gelen hatırlatma, sonraki ilk iş gününe kalır. holidays: bugünün 30 gün öncesinden 14 gün sonrasına.
public class ReminderCalendar(Company company, DateOnly today, IReadOnlyDictionary<DateOnly, HolidayDay> holidays)
{
    public const int DaysBack = 30;
    public const int DaysAhead = 14;

    public DateOnly Today
    {
        get { return today; }
    }

    public bool IsWorkDay(DateOnly date)
    {
        return ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date)).IsWorkDay;
    }

    // date gününden bugüne kadar hiç iş günü geçmediyse hatırlatmanın günü bugündür
    public bool IsDue(DateOnly date)
    {
        if (date > today)
        {
            return false;
        }

        for (DateOnly day = date; day < today; day = day.AddDays(1))
        {
            if (IsWorkDay(day))
            {
                return false;
            }
        }

        return true;
    }

    // Geciken işlerin haftalık günü: pazartesi, tatilse haftanın ilk iş günü
    public bool IsWeeklyReminderDay()
    {
        DateOnly monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        return IsDue(monday);
    }

    // Bugünden sonraki ilk iş günü (uzun tatilde en fazla 14 gün ileri bakılır)
    public DateOnly NextWorkDay()
    {
        DateOnly day = today.AddDays(1);
        while (!IsWorkDay(day) && day < today.AddDays(DaysAhead))
        {
            day = day.AddDays(1);
        }

        return day;
    }
}