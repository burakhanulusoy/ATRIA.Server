using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Özetlerden KODLA hazırlanan cevaplar: bir dönemin kararları, açık kalan konular, son toplantı.
// Liste yapay zekâya yazdırılmaz: madde atlanmaz, uydurulmaz, masrafı olmaz.
public class MeetingListAnswerer(
    MeetingHistoryAccess historyAccess, IMeetingReadService meetingReadService, RememberedMeetingLoader loader)
{
    private const int MaxMeetings = 30;
    private const int MaxLines = 20;
    private const int DefaultDays = 30;   // Soruda dönem geçmiyorsa

    public async Task<AssistantContent> ListDecisionsAsync(MeetingPeriod period, CancellationToken cancellationToken)
    {
        return await ListAsync(period, s => s.Decisions, "karar", "karar alınmamış", note: null, cancellationToken);
    }

    public async Task<AssistantContent> ListOpenIssuesAsync(MeetingPeriod period, CancellationToken cancellationToken)
    {
        return await ListAsync(period, s => s.OpenIssues, "açık konu", "açık kalan konu yok",
            "Sonraki toplantılarda karara bağlanmış olabilir.", cancellationToken);
    }

    // "Son toplantıda ne konuşuldu?": kişinin KATILDIĞI, özeti olan son toplantı
    public async Task<AssistantContent> DescribeLastMeetingAsync(CancellationToken cancellationToken)
    {
        MeetingHistoryViewer viewer = (await historyAccess.LoadViewerAsync())!;   // Uca sadece şirket kullanıcısı girebilir

        Guid? meetingId = await meetingReadService.FindLastAttendedSummaryIdAsync(viewer.UserId, cancellationToken);
        RememberedMeeting? last = meetingId is Guid id
            ? (await loader.LoadAsync([id], viewer, withTasks: true, cancellationToken)).FirstOrDefault()
            : null;
        if (last is null)
        {
            return new AssistantContent("Katıldığın, özeti olan bir toplantı yok.");
        }

        AssistantContent summary = AssistantTexts.MeetingSummaryReady(
            last.Meeting, last.Summary, last.Tasks.Where(t => t.AssigneeId == viewer.UserId).ToList());
        return summary with { CanRate = true, UseInFollowUp = true };
    }

    // noun: "karar", "açık konu". emptyText: hiç madde yoksa cümlenin sonu.
    private async Task<AssistantContent> ListAsync(
        MeetingPeriod period, Func<MeetingSummaryContent, IReadOnlyList<string>> select,
        string noun, string emptyText, string? note, CancellationToken cancellationToken)
    {
        MeetingHistoryViewer viewer = (await historyAccess.LoadViewerAsync())!;
        DateOnly today = AppTimeZone.TodayInTurkey();
        MeetingPeriod range = period.IsEmpty ? new MeetingPeriod(today.AddDays(1 - DefaultDays), today) : period;
        string when = period.IsEmpty ? $"Son {DefaultDays} günde" : DescribePeriod(range, today);

        IReadOnlyList<Guid> ids = await meetingReadService.GetVisibleSummaryIdsAsync(
            MeetingHistoryPolicy.ToScope(viewer), range.FromUtc, range.ToUtc, cancellationToken);
        if (ids.Count == 0)
        {
            return Answer($"{when} görebildiğin, özeti olan bir toplantı yok.");
        }

        List<RememberedMeeting> meetings = (await loader.LoadAsync(
                ids.Take(MaxMeetings).ToList(), viewer, withTasks: false, cancellationToken))
            .Where(m => select(m.Summary).Count > 0)
            .ToList();
        if (meetings.Count == 0)
        {
            return Answer($"{when} görebildiğin toplantılarda {emptyText}.");
        }

        List<AssistantLine> lines = meetings
            .SelectMany(m => select(m.Summary).Select(item => new AssistantLine(item, Label(m.Meeting))))
            .ToList();
        bool isCut = lines.Count > MaxLines || ids.Count > MaxMeetings;
        List<AssistantLine> shown = lines.Take(MaxLines).ToList();
        HashSet<string?> shownLabels = shown.Select(l => l.Label).ToHashSet();

        string? text = isCut ? "Hepsi sığmadı, en yenileri yazdım. Daha kısa bir dönem sorabilirsin." : note;
        return Answer($"{when} {meetings.Count} toplantıda {lines.Count} {noun}") with
        {
            Text = text,
            Lines = shown,
            Sources = meetings
                .Where(m => shownLabels.Contains(Label(m.Meeting)))
                .Select(m => AssistantTexts.MeetingSource(m.Meeting, m.CanOpenMinutes))
                .ToList()
        };
    }

    private static AssistantContent Answer(string title)
    {
        return new AssistantContent(title, CanRate: true, UseInFollowUp: true);
    }

    // "Sprint Planlama, 3 Aralık": aynı etiketli satırlar Angular'da tek başlık altında durur
    private static string Label(Meeting meeting)
    {
        return $"{meeting.Title}, {AssistantDates.DayAndMonth(DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(meeting.StartedAt)))}";
    }

    private static string DescribePeriod(MeetingPeriod period, DateOnly today)
    {
        DateOnly from = period.From ?? DateOnly.MinValue;
        DateOnly to = period.To ?? today;
        DateOnly monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        if (from == today && to == today)
        {
            return "Bugün";
        }

        if (from == monday && to >= today && to <= monday.AddDays(6))
        {
            return "Bu hafta";
        }

        if (from == monthStart && to >= today && to < monthStart.AddMonths(1))
        {
            return "Bu ay";
        }

        if (period.From is null)
        {
            return $"{AssistantDates.Until(to)} kadar";
        }

        return from == to ? AssistantDates.On(from) : $"{AssistantDates.Range(from, to)} arasında";
    }
}