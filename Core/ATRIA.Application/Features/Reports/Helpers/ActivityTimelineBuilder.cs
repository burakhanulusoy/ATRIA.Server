using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Helpers;

// Bir kişinin bir zaman aralığındaki akışı: dilimler (Aktif, Uzakta, Toplantıda, Görüşmede, Çevrimdışı, Öğle arası)
// ve toplamlar. Gece özeti, "Bugünün akışı" ve Raporum bunu kullanır; tek hesap, her yerde aynı sonuç.
//
// Kurallar:
// - Bir andaki durum = o andan önceki SON aktiflik kaydı. Hiç kayıt yoksa Çevrimdışı.
// - Öğle arası (şirket ayarı) her şeyden önce gelir ve hiçbir süreye sayılmaz (16 Aralık 2026 kararı).
// - Çevrimiçiyken (aktif ya da uzakta) görüşmedeyse Görüşmede, toplantıdaysa Toplantıda. İkisi de AKTİF sayılır:
//   toplantıda ve görüşmede geçen uzakta süre aktiftir (15 Aralık 2026 kararı).
// - Çevrimdışıyken toplantı ya da görüşme dilimi açılmaz (Atria kapalı).
public static class ActivityTimelineBuilder
{
    // events: bu kişinin kayıtları; aralık başlamadan önceki son kaydı da içermeli (IReportReadService böyle verir).
    // Aralığın dışındaki kayıtlar da verilebilir: öncekiler başlangıç durumunu belirler, sonrakiler yok sayılır.
    public static ActivityTimeline Build(
        DateTime fromUtc,
        DateTime toUtc,
        IEnumerable<ActivityEventRow> events,
        IEnumerable<PresenceInterval> meetings,
        IEnumerable<PresenceInterval> calls,
        UtcRange? lunch = null)
    {
        var timeline = new ActivityTimeline();
        if (toUtc <= fromUtc)
        {
            return timeline;
        }

        List<ActivityEventRow> orderedEvents = events.OrderBy(e => e.OccurredAt).ToList();
        List<PresenceInterval> meetingList = meetings.ToList();
        List<PresenceInterval> callList = calls.ToList();

        // Dilim sınırları: aralığın başı ve sonu, aradaki her durum değişimi, her toplantı ve görüşme başı/sonu, öğle arası
        var points = new SortedSet<DateTime> { fromUtc, toUtc };
        foreach (ActivityEventRow activityEvent in orderedEvents)
        {
            AddIfInside(points, activityEvent.OccurredAt, fromUtc, toUtc);
        }
        foreach (PresenceInterval interval in meetingList.Concat(callList))
        {
            AddIfInside(points, interval.StartAt, fromUtc, toUtc);
            AddIfInside(points, interval.EndAt, fromUtc, toUtc);
        }
        if (lunch is not null)
        {
            AddIfInside(points, lunch.Start, fromUtc, toUtc);
            AddIfInside(points, lunch.End, fromUtc, toUtc);
        }

        DateTime[] boundaries = points.ToArray();
        ActivityState state = ActivityState.Offline;
        int eventIndex = 0;

        for (int i = 0; i < boundaries.Length - 1; i++)
        {
            DateTime start = boundaries[i];
            DateTime end = boundaries[i + 1];

            // Bu dilimin başına kadar gelen kayıtlar durumu belirler
            while (eventIndex < orderedEvents.Count && orderedEvents[eventIndex].OccurredAt <= start)
            {
                state = orderedEvents[eventIndex].State;
                eventIndex++;
            }

            (ActivityTimelineState sliceState, string? label) = Resolve(state, start, meetingList, callList, lunch);
            timeline.Add(sliceState, start, end, label);
        }

        return timeline;
    }

    private static (ActivityTimelineState State, string? Label) Resolve(
        ActivityState state, DateTime at, List<PresenceInterval> meetings, List<PresenceInterval> calls, UtcRange? lunch)
    {
        if (lunch is not null && lunch.Start <= at && lunch.End > at)
        {
            return (ActivityTimelineState.LunchBreak, null);
        }

        if (state == ActivityState.Offline)
        {
            return (ActivityTimelineState.Offline, null);
        }

        PresenceInterval? call = calls.FirstOrDefault(c => c.StartAt <= at && c.EndAt > at);
        if (call is not null)
        {
            return (ActivityTimelineState.InCall, call.Label);
        }

        PresenceInterval? meeting = meetings.FirstOrDefault(m => m.StartAt <= at && m.EndAt > at);
        if (meeting is not null)
        {
            return (ActivityTimelineState.InMeeting, meeting.Label);
        }

        return (state == ActivityState.Away ? ActivityTimelineState.Away : ActivityTimelineState.Active, null);
    }

    private static void AddIfInside(SortedSet<DateTime> points, DateTime value, DateTime fromUtc, DateTime toUtc)
    {
        if (value > fromUtc && value < toUtc)
        {
            points.Add(value);
        }
    }
}

// Akışın sonucu. Toplamlar saniye; öğle arası hiçbirine girmez.
public class ActivityTimeline
{
    private readonly List<ActivityTimelineSegment> segments = [];
    private double activeSeconds;
    private double awaySeconds;
    private double meetingSeconds;
    private double callSeconds;

    public IReadOnlyList<ActivityTimelineSegment> Segments => segments;

    public int OnlineSeconds => (int)Math.Round(activeSeconds + awaySeconds + meetingSeconds + callSeconds);
    public int ActiveSeconds => (int)Math.Round(activeSeconds + meetingSeconds + callSeconds);   // Toplantı ve görüşme dahil
    public int AwaySeconds => (int)Math.Round(awaySeconds);
    public int MeetingSeconds => (int)Math.Round(meetingSeconds);
    public int CallSeconds => (int)Math.Round(callSeconds);

    public DateTime? FirstOnlineAt => segments.FirstOrDefault(s => IsOnline(s.State))?.StartAt;
    public DateTime? LastOnlineAt => segments.LastOrDefault(s => IsOnline(s.State))?.EndAt;

    // Dilim ekler; bir önceki dilimle aynı tür ve etiketteyse onu uzatır
    internal void Add(ActivityTimelineState state, DateTime start, DateTime end, string? label)
    {
        double seconds = (end - start).TotalSeconds;
        switch (state)
        {
            case ActivityTimelineState.Active: activeSeconds += seconds; break;
            case ActivityTimelineState.Away: awaySeconds += seconds; break;
            case ActivityTimelineState.InMeeting: meetingSeconds += seconds; break;
            case ActivityTimelineState.InCall: callSeconds += seconds; break;
        }

        if (segments.Count > 0 && segments[^1].State == state && segments[^1].Label == label && segments[^1].EndAt == start)
        {
            segments[^1] = segments[^1] with { EndAt = end };
            return;
        }

        segments.Add(new ActivityTimelineSegment(state, start, end, label));
    }

    private static bool IsOnline(ActivityTimelineState state)
    {
        return state is not (ActivityTimelineState.Offline or ActivityTimelineState.LunchBreak);
    }
}

// Label: toplantı diliminde toplantının adı, görüşme diliminde görüşülen kişinin adı
public record ActivityTimelineSegment(ActivityTimelineState State, DateTime StartAt, DateTime EndAt, string? Label);