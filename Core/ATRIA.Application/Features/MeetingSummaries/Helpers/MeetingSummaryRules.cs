using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Helpers;

public static class MeetingSummaryRules
{
    public const int MaxOverviewLength = 2000;
    public const int MaxItems = 20;            // Bölüm başına satır
    public const int MaxItemLength = 500;

    private static readonly TimeSpan EditWindow = TimeSpan.FromHours(24);

    // Süre özetin hazır olduğu andan başlar: geç çıkan özette de yöneticiye tam 24 saat kalır
    public static DateTime? EditUntil(MeetingSummary summary)
    {
        return summary.ReadyAt + EditWindow;
    }

    public static bool CanEdit(MeetingSummary summary, DateTime now)
    {
        return summary.Status == MeetingSummaryStatus.Ready && now < EditUntil(summary);
    }
}