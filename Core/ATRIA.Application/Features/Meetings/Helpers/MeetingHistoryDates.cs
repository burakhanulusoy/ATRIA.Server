using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Geçmiş listesinin tarih aralığı ve süre hesapları TEK yerde (liste, Excel, tutanak ve PDF aynı sonucu versin)
public static class MeetingHistoryDates
{
    public const int DefaultDays = 30;     // Tarih verilmezse: son 30 gün (bugün dahil)
    public const int MaxMonths = 12;       // En geniş aralık: 12 ay

    // Boş bırakılan tarihleri doldurur: bitiş yoksa bugün, başlangıç yoksa bitişten 30 gün geriye
    public static (DateOnly From, DateOnly To) Resolve(DateOnly? from, DateOnly? to, DateOnly today)
    {
        DateOnly end = to ?? today;
        DateOnly start = from ?? end.AddDays(-(DefaultDays - 1));
        return (start, end);
    }

    // Aralık 12 ayı geçiyor mu? (1 Ocak - 1 Ocak ertesi yıl kabul, bir gün fazlası değil)
    public static bool IsWithinMaxRange(DateOnly from, DateOnly to)
    {
        return to <= from.AddMonths(MaxMonths);
    }

    // Sorgu filtresi: Türkiye günleri UTC'ye çevrilir, bitiş günü dahil
    public static MeetingHistoryFilter ToFilter(DateOnly from, DateOnly to, MeetingType? type, Guid? departmentId, string? search)
    {
        string? trimmedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        return new MeetingHistoryFilter(
            AppTimeZone.TurkeyDayStartUtc(from),
            AppTimeZone.TurkeyDayStartUtc(to.AddDays(1)),
            type,
            departmentId,
            trimmedSearch);
    }

    // Toplantının süresi (dakika). Bir dakikadan kısa toplantı 1 dakika yazılır.
    public static int DurationMinutes(DateTime startedAt, DateTime? endedAt)
    {
        if (endedAt is null)
        {
            return 0;
        }

        return Math.Max(1, (int)Math.Round((endedAt.Value - startedAt).TotalMinutes));
    }

    // Kişinin odada kaldığı toplam süre (dakika). Hiç girmediyse 0, girdiyse en az 1.
    public static int ConnectedMinutes(int connectedSeconds, DateTime? firstJoinedAt)
    {
        if (firstJoinedAt is null)
        {
            return 0;
        }

        return Math.Max(1, (int)Math.Round(connectedSeconds / 60.0));
    }
}