using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Helpers;

// Bir günün raporda sayılan mesai aralığı (Türkiye saati). Çalışma günü değilse IsWorkDay false ve sebebi.
// HolidayName arifede de dolu (mesai var ama 13:00'te biter).
public record ReportWorkDay(
    DateOnly Date,
    bool IsWorkDay,
    TimeOnly Start,
    TimeOnly End,
    ReportDayOffReason? OffReason,
    string? HolidayName)
{
    public DateTime StartUtc => AppTimeZone.TurkeyTimeToUtc(Date, Start);
    public DateTime EndUtc => AppTimeZone.TurkeyTimeToUtc(Date, End);

    // Planlanan mesai süresi (saniye). Çalışma günü değilse 0.
    public int PlannedSeconds => IsWorkDay ? (int)(End - Start).TotalSeconds : 0;

    public static ReportWorkDay Off(DateOnly date, ReportDayOffReason reason, string? holidayName = null)
    {
        return new ReportWorkDay(date, false, default, default, reason, holidayName);
    }
}

// Raporların gün kuralları (15 Aralık 2026 kararları):
// - Sadece şirketin çalışma günleri ve mesai saatleri sayılır; tam gün tatil sayılmaz.
// - Arife (yarım gün tatil): mesai 13:00'te biter.
// - Tam gün onaylı izin: gün sayılmaz. Yarım gün izin: sabah izinliyse 13:00'ten, öğleden sonra izinliyse 13:00'e kadar.
// Mesai saatleri değişirse geçmiş özetler yeniden hesaplanmaz (her gün, özetlendiği geceki ayarla hesaplanır).
public static class ReportWorkDayRules
{
    // Yarım günün bölündüğü saat (arife ve yarım gün izni)
    public static readonly TimeOnly HalfDaySplit = new(13, 0);

    // Şirketin o günkü mesaisi (kişiden bağımsız)
    public static ReportWorkDay ForCompany(Company company, DateOnly date, HolidayDay? holiday)
    {
        if (!company.WorkDays.HasFlag(ToWorkDay(date.DayOfWeek)))
        {
            return ReportWorkDay.Off(date, ReportDayOffReason.NotWorkDay);
        }

        if (holiday is { IsHalfDay: false })
        {
            return ReportWorkDay.Off(date, ReportDayOffReason.Holiday, holiday.Name);
        }

        TimeOnly start = company.WorkStartTime;
        TimeOnly end = company.WorkEndTime;

        // Arife: öğleden sonra tatil
        if (holiday is { IsHalfDay: true } && end > HalfDaySplit)
        {
            end = HalfDaySplit;
        }

        if (end <= start)
        {
            return ReportWorkDay.Off(date, ReportDayOffReason.Holiday, holiday?.Name);
        }

        return new ReportWorkDay(date, true, start, end, null, holiday?.Name);
    }

    // Kişinin o günkü mesaisi: şirketin mesaisinden izni düşülür
    public static ReportWorkDay ForUser(ReportWorkDay companyDay, UserLeaveDay? leave)
    {
        if (!companyDay.IsWorkDay || leave is null)
        {
            return companyDay;
        }

        if (leave.HalfDay is null)
        {
            return ReportWorkDay.Off(companyDay.Date, ReportDayOffReason.OnLeave, companyDay.HolidayName);
        }

        TimeOnly start = companyDay.Start;
        TimeOnly end = companyDay.End;

        if (leave.HalfDay == HalfDayPart.Morning && start < HalfDaySplit)
        {
            start = HalfDaySplit;
        }
        else if (leave.HalfDay == HalfDayPart.Afternoon && end > HalfDaySplit)
        {
            end = HalfDaySplit;
        }

        if (end <= start)
        {
            return ReportWorkDay.Off(companyDay.Date, ReportDayOffReason.OnLeave, companyDay.HolidayName);
        }

        return companyDay with { Start = start, End = end };
    }

    // Kişinin o günkü izinleri tek kayda: tam gün izin varsa ya da sabah ve öğleden sonra ikisi de izinliyse tam gün
    public static UserLeaveDay? MergeLeaves(Guid userId, IEnumerable<UserLeaveDay> leaves)
    {
        List<UserLeaveDay> own = leaves.Where(l => l.UserId == userId).ToList();
        if (own.Count == 0)
        {
            return null;
        }

        bool fullDay = own.Any(l => l.HalfDay is null)
                       || own.Select(l => l.HalfDay).Distinct().Count() > 1;

        return fullDay ? new UserLeaveDay(userId, null) : own[0];
    }

    private static WorkDays ToWorkDay(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => WorkDays.Monday,
            DayOfWeek.Tuesday => WorkDays.Tuesday,
            DayOfWeek.Wednesday => WorkDays.Wednesday,
            DayOfWeek.Thursday => WorkDays.Thursday,
            DayOfWeek.Friday => WorkDays.Friday,
            DayOfWeek.Saturday => WorkDays.Saturday,
            _ => WorkDays.Sunday
        };
    }
}