using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Enums;

namespace ATRIA.UnitTests.Reports;

// "Bugün ne kadar aktiftim?" Aktiflik kayıtlarından süre hesabı.
public class ActivityTimelineBuilderTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void NoEvents_MeansOffline()
    {
        ActivityTimeline timeline = Build(from: 6, to: 15);

        Assert.Equal(0, timeline.OnlineSeconds);
        Assert.Null(timeline.FirstOnlineAt);
    }

    [Fact]
    public void ActiveUntilOffline_CountsTheTimeBetween()
    {
        ActivityTimeline timeline = Build(from: 6, to: 15, events:
        [
            Event(ActivityState.Active, At(6)),
            Event(ActivityState.Offline, At(7))
        ]);

        Assert.Equal(3600, timeline.ActiveSeconds);
        Assert.Equal(At(7), timeline.LastOnlineAt);
    }

    [Fact]
    public void EventBeforeTheRange_SetsTheStartingState()
    {
        // Mesai 06:00'da başlıyor ama kişi 05:00'te bağlanmış: mesainin başından itibaren aktif
        ActivityTimeline timeline = Build(from: 6, to: 7, events: [Event(ActivityState.Active, At(5))]);

        Assert.Equal(3600, timeline.ActiveSeconds);
    }

    [Fact]
    public void AwayDuringMeeting_CountsAsActive()
    {
        // Toplantıda dinlerken fareye dokunulmaz: "uzakta" görünse de çalışıyordur
        ActivityTimeline timeline = Build(from: 6, to: 15,
            events:
            [
                Event(ActivityState.Active, At(6)),
                Event(ActivityState.Away, At(6, 30)),
                Event(ActivityState.Offline, At(8))
            ],
            meetings: [Interval(At(6, 30), At(7, 30))]);

        Assert.Equal(3600, timeline.MeetingSeconds);
        Assert.Equal(5400, timeline.ActiveSeconds);   // 30 dakika aktif + 60 dakika toplantı
        Assert.Equal(1800, timeline.AwaySeconds);     // Toplantıdan sonraki 30 dakika
    }

    [Fact]
    public void MeetingWhileOffline_IsNotCounted()
    {
        ActivityTimeline timeline = Build(from: 6, to: 15, meetings: [Interval(At(8), At(9))]);

        Assert.Equal(0, timeline.MeetingSeconds);
    }

    [Fact]
    public void LunchBreak_IsNotCounted()
    {
        ActivityTimeline timeline = Build(from: 6, to: 15,
            events: [Event(ActivityState.Active, At(6))],
            lunch: new UtcRange(At(9), At(10)));

        Assert.Equal(8 * 3600, timeline.OnlineSeconds);   // 9 saatlik mesaiden 1 saat öğle arası düşer
    }

    private static ActivityTimeline Build(
        int from, int to, ActivityEventRow[]? events = null, PresenceInterval[]? meetings = null, UtcRange? lunch = null)
    {
        return ActivityTimelineBuilder.Build(At(from), At(to), events ?? [], meetings ?? [], [], lunch);
    }

    private static DateTime At(int hour, int minute = 0)
    {
        return new DateTime(2026, 12, 21, hour, minute, 0, DateTimeKind.Utc);
    }

    private static ActivityEventRow Event(ActivityState state, DateTime at)
    {
        return new ActivityEventRow(UserId, state, at);
    }

    private static PresenceInterval Interval(DateTime start, DateTime end)
    {
        return new PresenceInterval(UserId, start, end, Guid.NewGuid(), "Deneme toplantısı");
    }
}