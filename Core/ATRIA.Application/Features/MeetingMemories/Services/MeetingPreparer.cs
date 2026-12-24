using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Yaklaşan toplantı için o konudaki eski toplantılardan hazırlık notu ve gündem taslağı.
// Yapay zekâ ikisinde de aynı şeyi yapar: konunun geçerli kararlarını ve hâlâ açık konularını seçer; mesajı kod kurar.
public class MeetingPreparer(MeetingAsker asker)
{
    // "Giriş ekranı için bilmen gerekenler": kararlar ve açık kalanlar
    public async Task<AiAnswer<AssistantContent>> PrepareAsync(MeetingRequest request, CancellationToken cancellationToken)
    {
        return await CollectAsync(request, BuildNotes, cancellationToken);
    }

    // "Sprint Planlama gündemi": açık kalan konular, kopyalanabilir
    public async Task<AiAnswer<AssistantContent>> WriteAgendaAsync(MeetingRequest request, CancellationToken cancellationToken)
    {
        return await CollectAsync(request, BuildAgenda, cancellationToken);
    }

    private async Task<AiAnswer<AssistantContent>> CollectAsync(
        MeetingRequest request, Func<Reply, IReadOnlyList<RememberedMeeting>, AssistantContent> build, CancellationToken cancellationToken)
    {
        AiAnswer<MeetingReply<Reply>> answer = await asker.AskAsync<Reply>(
            request, MeetingMemoryPrompts.Preparation, "meeting_preparation", ReplySchema(), cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        (Reply? reply, IReadOnlyList<RememberedMeeting> meetings) = answer.Value!;
        return new AiAnswer<AssistantContent>(reply is null ? AssistantTexts.NothingFound() : build(reply, meetings), null);
    }

    private static AssistantContent BuildNotes(Reply reply, IReadOnlyList<RememberedMeeting> meetings)
    {
        List<Item> decisions = KeepSupported(reply.Decisions, meetings);
        List<Item> openIssues = KeepSupported(reply.OpenIssues, meetings);
        if (decisions.Count + openIssues.Count == 0)
        {
            return AssistantTexts.NothingFound();
        }

        List<AssistantLine> lines =
        [
            .. decisions.Select(d => new AssistantLine(d.Text, "Alınan kararlar")),
            .. openIssues.Select(i => new AssistantLine(i.Text, "Açık kalan"))
        ];

        return new AssistantContent(
            $"{reply.Subject} için bilmen gerekenler",
            Lines: lines,
            Sources: MeetingGrounding.SourcesOf(decisions.Concat(openIssues).SelectMany(i => i.Meetings), meetings),
            CanRate: true,
            UseInFollowUp: true);
    }

    private static AssistantContent BuildAgenda(Reply reply, IReadOnlyList<RememberedMeeting> meetings)
    {
        List<Item> openIssues = KeepSupported(reply.OpenIssues, meetings);
        if (openIssues.Count == 0)
        {
            return AssistantTexts.NothingLeftOpen();
        }

        string title = $"{reply.Subject} gündemi";
        IEnumerable<string> items = openIssues.Select((item, index) => $"{index + 1}. {item.Text}");

        return new AssistantContent(
            title,
            Sources: MeetingGrounding.SourcesOf(openIssues.SelectMany(i => i.Meetings), meetings),
            CanRate: true,
            UseInFollowUp: true,
            Draft: string.Join("\n", items.Prepend(title)));
    }

    private static List<Item> KeepSupported(List<Item> items, IReadOnlyList<RememberedMeeting> meetings)
    {
        return items
            .Where(i => !string.IsNullOrWhiteSpace(i.Text) && MeetingGrounding.IsSupported(i.Meetings, meetings))
            .ToList();
    }

    // ---------- YAPAY ZEKÂNIN CEVAP BİÇİMİ (alan adları şemayla aynı olmalı) ----------

    private record Reply(string Subject, List<Item> Decisions, List<Item> OpenIssues);
    private record Item(string Text, List<int> Meetings);

    private static JsonObject ReplySchema()
    {
        return AiSchema.ObjectOf(
            ("subject", AiSchema.Text()),
            ("decisions", ItemList()),
            ("openIssues", ItemList()));
    }

    private static JsonObject ItemList()
    {
        return AiSchema.ListOf(AiSchema.ObjectOf(("text", AiSchema.Text()), ("meetings", AiSchema.ListOf(AiSchema.Integer()))));
    }
}