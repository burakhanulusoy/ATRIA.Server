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
    // Öğle arası: mesaiyle kesişen kısmı (yoksa boş). Planlanan mesaiden ve bütün sürelerden düşülür.
    public TimeOnly? LunchStart { get; init; }
    public TimeOnly? LunchEnd { get; init; }

    public bool IsHalfDayHoliday { get; init; }        // Arife: mesai 13:00'te biter
    public HalfDayPart? HalfDayLeave { get; init; }    // Yarım gün izinli (hangi yarı)
    public LeaveType? LeaveType { get; init; }         // İzinli ya da yarım gün izinliyse izin türü

    public DateTime StartUtc => AppTimeZone.TurkeyTimeToUtc(Date, Start);
    public DateTime EndUtc => AppTimeZone.TurkeyTimeToUtc(Date, End);

    public UtcRange? LunchUtc => LunchStart is TimeOnly lunchStart && LunchEnd is TimeOnly lunchEnd
        ? new UtcRange(AppTimeZone.TurkeyTimeToUtc(Date, lunchStart), AppTimeZone.TurkeyTimeToUtc(Date, lunchEnd))
        : null;

    // Planlanan mesai süresi (saniye), öğle arası düşülmüş. Çalışma günü değilse 0.
    public int PlannedSeconds
    {
        get
        {
            if (!IsWorkDay)
            {
                return 0;
            }

            double seconds = (End - Start).TotalSeconds;
            if (LunchStart is TimeOnly lunchStart && LunchEnd is TimeOnly lunchEnd)
            {
                seconds -= (lunchEnd - lunchStart).TotalSeconds;
            }

            return (int)seconds;
        }
    }

    public static ReportWorkDay Off(DateOnly date, ReportDayOffReason reason, string? holidayName = null)
    {
        return new ReportWorkDay(date, false, default, default, reason, holidayName);
    }
}

// UTC zaman aralığı
public record UtcRange(DateTime Start, DateTime End);

// Raporların gün kuralları (15 ve 16 Aralık 2026 kararları):
// - Sadece şirketin çalışma günleri ve mesai saatleri sayılır; tam gün tatil sayılmaz.
// - Arife (yarım gün tatil): mesai 13:00'te biter.
// - Tam gün onaylı izin: gün sayılmaz. Yarım gün izin: sabah izinliyse 13:00'ten, öğleden sonra izinliyse 13:00'e kadar.
// - Öğle arası (şirket ayarı): kişinin o günkü mesaisiyle kesişen kısmı düşülür (yarım günlerde de).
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
        bool isHalfDayHoliday = false;

        // Arife: öğleden sonra tatil
        if (holiday is { IsHalfDay: true } && end > HalfDaySplit)
        {
            end = HalfDaySplit;
            isHalfDayHoliday = true;
        }

        if (end <= start)
        {
            return ReportWorkDay.Off(date, ReportDayOffReason.Holiday, holiday?.Name);
        }

        return WithLunch(
            new ReportWorkDay(date, true, start, end, null, holiday?.Name) { IsHalfDayHoliday = isHalfDayHoliday },
            company.LunchStartTime,
            company.LunchEndTime);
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
            return ReportWorkDay.Off(companyDay.Date, ReportDayOffReason.OnLeave, companyDay.HolidayName) with { LeaveType = leave.Type };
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
            return ReportWorkDay.Off(companyDay.Date, ReportDayOffReason.OnLeave, companyDay.HolidayName) with { LeaveType = leave.Type };
        }

        // Öğle arası daralan mesaiyle yeniden kesiştirilir (sabah izinliyse 12:00-13:00 tamamen dışarıda kalır)
        return WithLunch(
            companyDay with { Start = start, End = end, HalfDayLeave = leave.HalfDay, LeaveType = leave.Type },
            companyDay.LunchStart,
            companyDay.LunchEnd);
    }

    // Kişinin o günkü izinleri tek kayda: tam gün izin varsa ya da sabah ve öğleden sonra ikisi de izinliyse tam gün
    public static UserLeaveDay? MergeLeaves(Guid userId, IEnumerable<UserLeaveDay> leaves)
    {
        List<UserLeaveDay> own = leaves.Where(l => l.UserId == userId).ToList();
        if (own.Count == 0)
        {
            return null;
        }

        UserLeaveDay? fullDay = own.FirstOrDefault(l => l.HalfDay is null);
        if (fullDay is not null)
        {
            return fullDay;
        }

        // Sabah ve öğleden sonra ayrı ayrı izinli: tam gün (türü ilk iznin türü)
        bool bothHalves = own.Select(l => l.HalfDay).Distinct().Count() > 1;
        return bothHalves ? own[0] with { HalfDay = null } : own[0];
    }

    // Öğle arasının mesaiyle kesişen kısmı; kesişmiyorsa öğle arası yok
    private static ReportWorkDay WithLunch(ReportWorkDay day, TimeOnly? lunchStart, TimeOnly? lunchEnd)
    {
        if (lunchStart is not TimeOnly start || lunchEnd is not TimeOnly end)
        {
            return day with { LunchStart = null, LunchEnd = null };
        }

        TimeOnly clippedStart = start > day.Start ? start : day.Start;
        TimeOnly clippedEnd = end < day.End ? end : day.End;

        return clippedEnd > clippedStart
            ? day with { LunchStart = clippedStart, LunchEnd = clippedEnd }
            : day with { LunchStart = null, LunchEnd = null };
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