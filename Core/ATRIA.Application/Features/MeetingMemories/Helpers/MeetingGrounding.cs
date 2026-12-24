using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Models;

namespace ATRIA.Application.Features.MeetingMemories.Helpers;

// Uydurma cevap çıkmasın diye yapay zekâ yazdığı her şeyin dayandığı toplantının numarasını da verir (1'den başlar).
// Dayanağı olmayan madde atılır, kaynak bağlantıları bu numaralardan çıkar.
public static class MeetingGrounding
{
    public static bool IsSupported(IReadOnlyList<int> numbers, IReadOnlyList<RememberedMeeting> meetings)
    {
        return numbers.Any(n => IsKnown(n, meetings));
    }

    // En yeni toplantı önce
    public static IReadOnlyList<AssistantAction> SourcesOf(IEnumerable<int> numbers, IReadOnlyList<RememberedMeeting> meetings)
    {
        return numbers
            .Where(n => IsKnown(n, meetings))
            .Distinct()
            .Select(n => meetings[n - 1])
            .OrderByDescending(m => m.Meeting.StartedAt)
            .Select(m => AssistantTexts.MeetingSource(m.Meeting, m.CanOpenMinutes))
            .ToList();
    }

    private static bool IsKnown(int number, IReadOnlyList<RememberedMeeting> meetings)
    {
        return number >= 1 && number <= meetings.Count;
    }
}