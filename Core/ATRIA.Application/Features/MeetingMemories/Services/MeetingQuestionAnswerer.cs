using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Toplantı sorusunu cevaplar. Yapay zekâ her cümlenin dayandığı toplantıyı da yazar (MeetingGrounding);
// dayanağı olmayan cümle atılır, hiç cümle kalmazsa "bilgi bulamadım" denir.
public class MeetingQuestionAnswerer(MeetingAsker asker)
{
    public async Task<AiAnswer<AssistantContent>> AnswerAsync(MeetingRequest request, CancellationToken cancellationToken)
    {
        AiAnswer<MeetingReply<Reply>> answer = await asker.AskAsync<Reply>(
            request, MeetingMemoryPrompts.Answer, "meeting_answer", ReplySchema(), cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        return new AiAnswer<AssistantContent>(Build(answer.Value!), null);
    }

    private static AssistantContent Build(MeetingReply<Reply> answer)
    {
        List<Sentence> supported = (answer.Reply?.Sentences ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.Text) && MeetingGrounding.IsSupported(s.Meetings, answer.Meetings))
            .ToList();
        if (supported.Count == 0)
        {
            return AssistantTexts.NothingFound();
        }

        return new AssistantContent(
            string.Join(" ", supported.Select(s => s.Text.Trim())),
            Sources: MeetingGrounding.SourcesOf(supported.SelectMany(s => s.Meetings), answer.Meetings),
            CanRate: true,
            UseInFollowUp: true);
    }

    // ---------- YAPAY ZEKÂNIN CEVAP BİÇİMİ (alan adları şemayla aynı olmalı) ----------

    private record Reply(List<Sentence> Sentences);
    private record Sentence(string Text, List<int> Meetings);

    private static JsonObject ReplySchema()
    {
        return AiSchema.ObjectOf(("sentences", AiSchema.ListOf(
            AiSchema.ObjectOf(("text", AiSchema.Text()), ("meetings", AiSchema.ListOf(AiSchema.Integer()))))));
    }
}