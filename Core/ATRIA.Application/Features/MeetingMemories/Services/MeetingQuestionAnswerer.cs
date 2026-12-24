using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Toplantı sorusunu cevaplar. Uydurma cevap çıkmasın diye yapay zekâ her cümlenin dayandığı toplantıyı da yazar;
// kod dayanağı olmayan cümleyi atar, hiç cümle kalmazsa "bilgi bulamadım" der.
public class MeetingQuestionAnswerer(MeetingMemorySearch memorySearch, AiClient aiClient)
{
    // search: aranacak kısa ifade (AssistantTextAnswerer çıkarır)
    public async Task<AiAnswer<AssistantContent>> AnswerAsync(string question, string search, AppUser asker, CancellationToken cancellationToken)
    {
        AiAnswer<IReadOnlyList<RememberedMeeting>> found = await memorySearch.FindAsync(search, cancellationToken);
        if (!found.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, found.Failure);
        }

        IReadOnlyList<RememberedMeeting> meetings = found.Value!;
        if (meetings.Count == 0)
        {
            return new AiAnswer<AssistantContent>(AssistantTexts.NothingFound(), null);
        }

        AiAnswer<Reply> answer = await aiClient.GenerateAsync<Reply>(AiJob.Assistant, asker.CompanyId,
            new AiGenerationRequest(MeetingMemoryPrompts.Answer,
                MeetingMemoryPrompts.WriteQuestion(question, asker.FullName, meetings), "meeting_answer", ReplySchema()),
            cancellationToken: cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        return new AiAnswer<AssistantContent>(Build(answer.Value!, meetings), null);
    }

    private static AssistantContent Build(Reply reply, IReadOnlyList<RememberedMeeting> meetings)
    {
        List<Sentence> supported = reply.Sentences
            .Where(s => !string.IsNullOrWhiteSpace(s.Text) && s.Meetings.Any(IsKnown))
            .ToList();
        if (supported.Count == 0)
        {
            return AssistantTexts.NothingFound();
        }

        List<Meeting> usedMeetings = supported
            .SelectMany(s => s.Meetings)
            .Where(IsKnown)
            .Distinct()
            .Select(n => meetings[n - 1].Meeting)
            .OrderByDescending(m => m.StartedAt)
            .ToList();
        HashSet<Guid> openable = meetings.Where(m => m.CanOpenMinutes).Select(m => m.Meeting.Id).ToHashSet();

        return new AssistantContent(
            string.Join(" ", supported.Select(s => s.Text.Trim())),
            Sources: usedMeetings.Select(m => AssistantTexts.MeetingSource(m, openable.Contains(m.Id))).ToList(),
            CanRate: true,
            UseInFollowUp: true);

        bool IsKnown(int number)
        {
            return number >= 1 && number <= meetings.Count;
        }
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