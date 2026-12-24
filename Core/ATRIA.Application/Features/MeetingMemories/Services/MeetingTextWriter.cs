using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Toplantıdan yazı: "Sprint Planlama kararlarını müşteriye e-posta yap". Dayandığı toplantı yoksa taslak verilmez.
public class MeetingTextWriter(MeetingAsker asker)
{
    public async Task<AiAnswer<AssistantContent>> WriteAsync(
        MeetingRequest request, SensitiveNumbers numbers, CancellationToken cancellationToken)
    {
        AiAnswer<MeetingReply<Reply>> answer = await asker.AskAsync<Reply>(
            request, MeetingMemoryPrompts.Writing, "meeting_text", ReplySchema(), cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        return new AiAnswer<AssistantContent>(Build(answer.Value!, numbers), null);
    }

    private static AssistantContent Build(MeetingReply<Reply> answer, SensitiveNumbers numbers)
    {
        Reply? reply = answer.Reply;
        if (reply is null || string.IsNullOrWhiteSpace(reply.Text) || !MeetingGrounding.IsSupported(reply.Meetings, answer.Meetings))
        {
            return AssistantTexts.NothingFound();
        }

        return AssistantDrafts.Create(
            AssistantWritingKind.Drafted, reply.Text, numbers, MeetingGrounding.SourcesOf(reply.Meetings, answer.Meetings));
    }

    // ---------- YAPAY ZEKÂNIN CEVAP BİÇİMİ (alan adları şemayla aynı olmalı) ----------

    private record Reply(string Text, List<int> Meetings);

    private static JsonObject ReplySchema()
    {
        return AiSchema.ObjectOf(("text", AiSchema.Text()), ("meetings", AiSchema.ListOf(AiSchema.Integer())));
    }
}