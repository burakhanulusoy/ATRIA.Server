using ATRIA.Application.Constants;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Helpers;

// Saat saat dakikalar (Türkiye saati, 24 elemanlı dizi; [9] = 09:00-10:00). "Ofis doluluğu" ısı haritası için.
public static class HourlyActivity
{
    // Akıştaki çevrimiçi dilimlerin (aktif, uzakta, toplantıda, görüşmede) saatlere dağılımı
    public static int[] OnlineMinutesByHour(IEnumerable<ActivityTimelineSegment> segments)
    {
        var seconds = new double[24];

        foreach (ActivityTimelineSegment segment in segments)
        {
            if (segment.State is ActivityTimelineState.Offline or ActivityTimelineState.LunchBreak)
            {
                continue;
            }

            DateTime start = AppTimeZone.ToTurkeyTime(segment.StartAt);
            DateTime end = AppTimeZone.ToTurkeyTime(segment.EndAt);

            // Dilimi saat sınırlarında böl (mesai aynı gün içinde olduğu için gün geçişi yok)
            while (start < end)
            {
                DateTime hourEnd = new DateTime(start.Year, start.Month, start.Day, start.Hour, 0, 0).AddHours(1);
                DateTime sliceEnd = hourEnd < end ? hourEnd : end;
                seconds[start.Hour] += (sliceEnd - start).TotalSeconds;
                start = sliceEnd;
            }
        }

        return seconds.Select(s => (int)Math.Round(s / 60)).ToArray();
    }

    // O gün o saatte çalışılması gereken dakikalar: mesai aralığıyla kesişen kısım, öğle arası düşülür
    public static int[] ExpectedMinutesByHour(ReportWorkDay day)
    {
        var minutes = new int[24];
        if (!day.IsWorkDay)
        {
            return minutes;
        }

        int workStart = MinuteOfDay(day.Start);
        int workEnd = MinuteOfDay(day.End);
        int? lunchStart = day.LunchStart is TimeOnly ls ? MinuteOfDay(ls) : null;
        int? lunchEnd = day.LunchEnd is TimeOnly le ? MinuteOfDay(le) : null;

        for (int hour = 0; hour < 24; hour++)
        {
            int hourStart = hour * 60;
            int hourEnd = hourStart + 60;

            int expected = Overlap(hourStart, hourEnd, workStart, workEnd);
            if (lunchStart is int lunchFrom && lunchEnd is int lunchTo)
            {
                expected -= Overlap(hourStart, hourEnd, lunchFrom, lunchTo);
            }

            minutes[hour] = Math.Max(0, expected);
        }

        return minutes;
    }

    private static int MinuteOfDay(TimeOnly time)
    {
        return time.Hour * 60 + time.Minute;
    }

    private static int Overlap(int start, int end, int otherStart, int otherEnd)
    {
        return Math.Max(0, Math.Min(end, otherEnd) - Math.Max(start, otherStart));
    }
}