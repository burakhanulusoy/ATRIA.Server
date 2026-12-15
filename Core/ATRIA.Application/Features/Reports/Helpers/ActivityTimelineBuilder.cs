using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Helpers;

// Bir kişinin bir zaman aralığındaki akışı: dilimler (Aktif, Uzakta, Toplantıda, Görüşmede, Çevrimdışı) ve toplamlar.
// Hem gece özeti hem "Bugünün akışı" bunu kullanır; tek hesap, iki yerde aynı sonuç.
//
// Kurallar:
// - Bir andaki durum = o andan önceki SON aktiflik kaydı. Hiç kayıt yoksa Çevrimdışı.
// - Çevrimiçiyken (aktif ya da uzakta) görüşmedeyse Görüşmede, toplantıdaysa Toplantıda. İkisi de AKTİF sayılır:
//   toplantıda ve görüşmede geçen uzakta süre aktiftir (15 Aralık 2026 kararı).
// - Çevrimdışıyken toplantı ya da görüşme dilimi açılmaz (Atria kapalı).
public static class ActivityTimelineBuilder
{
    // events: SADECE bu kişinin kayıtları, aralık başlamadan önceki son kaydı da içerir (IReportReadService böyle verir)
    public static ActivityTimeline Build(
        DateTime fromUtc,
        DateTime toUtc,
        IEnumerable<ActivityEventRow> events,
        IEnumerable<PresenceInterval> meetings,
        IEnumerable<PresenceInterval> calls)
    {
        var timeline = new ActivityTimeline();
        if (toUtc <= fromUtc)
        {
            return timeline;
        }

        List<ActivityEventRow> orderedEvents = events.OrderBy(e => e.OccurredAt).ToList();
        List<PresenceInterval> meetingList = meetings.ToList();
        List<PresenceInterval> callList = calls.ToList();

        // Dilim sınırları: aralığın başı ve sonu, aradaki her durum değişimi, her toplantı ve görüşme başı/sonu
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

            ActivityTimelineState sliceState = Resolve(state, start, meetingList, callList);
            timeline.Add(sliceState, start, end);
        }

        return timeline;
    }

    private static ActivityTimelineState Resolve(
        ActivityState state, DateTime at, List<PresenceInterval> meetings, List<PresenceInterval> calls)
    {
        if (state == ActivityState.Offline)
        {
            return ActivityTimelineState.Offline;
        }

        if (calls.Any(c => c.StartAt <= at && c.EndAt > at))
        {
            return ActivityTimelineState.InCall;
        }

        if (meetings.Any(m => m.StartAt <= at && m.EndAt > at))
        {
            return ActivityTimelineState.InMeeting;
        }

        return state == ActivityState.Away ? ActivityTimelineState.Away : ActivityTimelineState.Active;
    }

    private static void AddIfInside(SortedSet<DateTime> points, DateTime value, DateTime fromUtc, DateTime toUtc)
    {
        if (value > fromUtc && value < toUtc)
        {
            points.Add(value);
        }
    }
}

// Akışın sonucu. Toplamlar saniye.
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

    public DateTime? FirstOnlineAt => segments.FirstOrDefault(s => s.State != ActivityTimelineState.Offline)?.StartAt;
    public DateTime? LastOnlineAt => segments.LastOrDefault(s => s.State != ActivityTimelineState.Offline)?.EndAt;

    // Dilim ekler; bir önceki dilimle aynı türdeyse onu uzatır
    internal void Add(ActivityTimelineState state, DateTime start, DateTime end)
    {
        double seconds = (end - start).TotalSeconds;
        switch (state)
        {
            case ActivityTimelineState.Active: activeSeconds += seconds; break;
            case ActivityTimelineState.Away: awaySeconds += seconds; break;
            case ActivityTimelineState.InMeeting: meetingSeconds += seconds; break;
            case ActivityTimelineState.InCall: callSeconds += seconds; break;
        }

        if (segments.Count > 0 && segments[^1].State == state && segments[^1].EndAt == start)
        {
            segments[^1] = segments[^1] with { EndAt = end };
            return;
        }

        segments.Add(new ActivityTimelineSegment(state, start, end));
    }
}

public record ActivityTimelineSegment(ActivityTimelineState State, DateTime StartAt, DateTime EndAt);