using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.UnitTests.Reports;

// Bir günde kaç saat mesai planlanmış? Raporlardaki yüzdelerin paydası budur.
// Şirketin varsayılanı: hafta içi 09:00-18:00, öğle arası 12:00-13:00.
public class ReportWorkDayTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);
    private static readonly DateOnly Saturday = new(2026, 12, 26);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void NormalDay_IsEightHours_WithoutLunch()
    {
        ReportWorkDay day = ReportWorkDayRules.ForCompany(new Company(), Monday, holiday: null);

        Assert.True(day.IsWorkDay);
        Assert.Equal(Hours(8), day.PlannedSeconds);
    }

    [Fact]
    public void WorkStart_IsConvertedFromTurkeyTimeToUtc()
    {
        ReportWorkDay day = ReportWorkDayRules.ForCompany(new Company(), Monday, holiday: null);

        // Türkiye UTC+3: 09:00 mesai başlangıcı veritabanında 06:00
        Assert.Equal(new DateTime(2026, 12, 21, 6, 0, 0, DateTimeKind.Utc), day.StartUtc);
    }

    [Fact]
    public void Weekend_IsNotWorkDay()
    {
        ReportWorkDay day = ReportWorkDayRules.ForCompany(new Company(), Saturday, holiday: null);

        Assert.False(day.IsWorkDay);
        Assert.Equal(ReportDayOffReason.NotWorkDay, day.OffReason);
        Assert.Equal(0, day.PlannedSeconds);
    }

    [Fact]
    public void PublicHoliday_IsNotWorkDay()
    {
        ReportWorkDay day = ReportWorkDayRules.ForCompany(new Company(), Monday, new HolidayDay("Bayram", IsHalfDay: false));

        Assert.False(day.IsWorkDay);
        Assert.Equal(ReportDayOffReason.Holiday, day.OffReason);
    }

    [Fact]
    public void HolidayEve_EndsAtOnePm()
    {
        ReportWorkDay day = ReportWorkDayRules.ForCompany(new Company(), Monday, new HolidayDay("Arife", IsHalfDay: true));

        Assert.True(day.IsHalfDayHoliday);
        Assert.Equal(Hours(3), day.PlannedSeconds);   // 09:00-13:00, öğle arası düşülür
    }

    [Theory]
    [InlineData(HalfDayPart.Morning, 5)]     // 13:00-18:00, öğle arası dışarıda kalır
    [InlineData(HalfDayPart.Afternoon, 3)]   // 09:00-13:00, öğle arası düşülür
    public void HalfDayLeave_ShortensTheDay(HalfDayPart part, int expectedHours)
    {
        ReportWorkDay companyDay = ReportWorkDayRules.ForCompany(new Company(), Monday, holiday: null);

        ReportWorkDay day = ReportWorkDayRules.ForUser(companyDay, new UserLeaveDay(UserId, part, LeaveType.Annual));

        Assert.True(day.IsWorkDay);
        Assert.Equal(Hours(expectedHours), day.PlannedSeconds);
    }

    [Fact]
    public void MorningAndAfternoonLeaves_MakeFullDayOff()
    {
        ReportWorkDay companyDay = ReportWorkDayRules.ForCompany(new Company(), Monday, holiday: null);
        UserLeaveDay? leave = ReportWorkDayRules.MergeLeaves(UserId,
        [
            new UserLeaveDay(UserId, HalfDayPart.Morning, LeaveType.Annual),
            new UserLeaveDay(UserId, HalfDayPart.Afternoon, LeaveType.Annual)
        ]);

        ReportWorkDay day = ReportWorkDayRules.ForUser(companyDay, leave);

        Assert.False(day.IsWorkDay);
        Assert.Equal(ReportDayOffReason.OnLeave, day.OffReason);
    }

    private static int Hours(int hours)
    {
        return hours * 3600;
    }
}