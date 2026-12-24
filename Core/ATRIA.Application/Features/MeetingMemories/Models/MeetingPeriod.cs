using ATRIA.Application.Constants;
using System.Globalization;

namespace ATRIA.Application.Features.MeetingMemories.Models;

// Soruda geçen dönem ("bu hafta", "aralık ayında"). İki gün de dahil, Türkiye günü. Boş uç: o yönde sınır yok.
public record MeetingPeriod(DateOnly? From, DateOnly? To)
{
    private const string DateFormat = "yyyy-MM-dd";

    public bool IsEmpty
    {
        get { return From is null && To is null; }
    }

    public DateTime FromUtc
    {
        get { return From is DateOnly day ? AppTimeZone.TurkeyDayStartUtc(day) : DateTime.UnixEpoch; }
    }

    // Bu an dahil değil
    public DateTime ToUtc
    {
        get { return To is DateOnly day ? AppTimeZone.TurkeyDayStartUtc(day.AddDays(1)) : DateTime.UtcNow; }
    }

    // Tarihleri yapay zekâ yazar: okunamayan ya da anlamsız tarih yok sayılır
    public static MeetingPeriod Parse(string from, string to)
    {
        DateOnly? first = ParseDay(from);
        DateOnly? last = ParseDay(to);

        return first > last ? new MeetingPeriod(last, first) : new MeetingPeriod(first, last);
    }

    private static DateOnly? ParseDay(string text)
    {
        bool isDate = DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day);
        return isDate && day.Year is >= 2000 and <= 2100 ? day : null;
    }
}