using ATRIA.Application.Constants;

namespace ATRIA.Application.Features.SecurityMonitoring.Helpers;

// Seçili dönem, karşılaştırılan önceki dönem ve grafiğin çubukları (hepsi UTC, sınırlar Türkiye saatine göre).
//   24h: içinde bulunulan saat ve önceki 23 saat, saat saat
//   7d, 30d: bugün ve önceki günler, gün gün
// Önceki dönem tam 24 saat / 7 gün / 30 gün geriye kaydırılır ve AYNI SAATTE biter: bugün henüz bitmediği için
// önceki dönemin son günü de aynı yerde kesilir, karşılaştırma adil olur.
public sealed record SecurityPeriod(
    string Code,
    DateTime FromUtc,
    DateTime ToUtc,
    DateTime PreviousFromUtc,
    DateTime PreviousToUtc,
    int BucketHours,
    IReadOnlyList<DateTime> BucketStarts)
{
    public const string Default = "7d";
    private const int HoursInDay = 24;

    private static readonly Dictionary<string, int> DaysByCode = new() { ["24h"] = 1, ["7d"] = 7, ["30d"] = 30 };

    public static bool IsValid(string? code)
    {
        return string.IsNullOrWhiteSpace(code) || DaysByCode.ContainsKey(code.Trim());
    }

    public static SecurityPeriod Resolve(string? code, DateTime nowUtc)
    {
        string periodCode = string.IsNullOrWhiteSpace(code) ? Default : code.Trim();
        int days = DaysByCode[periodCode];
        bool isHourly = days == 1;

        int bucketHours = isHourly ? 1 : HoursInDay;
        int bucketCount = isHourly ? HoursInDay : days;

        // Türkiye'nin saat farkı tam saat (+3): saat başları UTC'de de saat başı
        DateTime from = isHourly
            ? nowUtc.Date.AddHours(nowUtc.Hour - (HoursInDay - 1))
            : AppTimeZone.TurkeyDayStartUtc(DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(nowUtc)).AddDays(1 - days));

        return new SecurityPeriod(
            periodCode,
            from,
            nowUtc,
            from.AddDays(-days),
            nowUtc.AddDays(-days),
            bucketHours,
            Enumerable.Range(0, bucketCount).Select(i => from.AddHours(i * bucketHours)).ToList());
    }

    // Bu an kaçıncı çubukta?
    public int BucketIndex(DateTime utcTime)
    {
        int index = (int)((utcTime - FromUtc).TotalHours / BucketHours);
        return Math.Clamp(index, 0, BucketStarts.Count - 1);
    }
}