using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Application.Features.MeetingMemories.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.Assistant.Services;

// Yazarak sorulan sorunun cevabı. Yapay zekâ önce sadece sorunun TÜRÜNÜ bulur, sonra:
//   - İzin, görev, bugün kim izinli: cevabı kod yazar, bu bilgiler yapay zekâya gitmez.
//   - Belli bir konu, toplantıdan yazı, hazırlık ve gündem: sadece soranın görebildiği özetlerden.
//   - Bir dönemin kararları, açık konular, son toplantı: MeetingListAnswerer, özetlerden kodla.
//   - Yazı yardımı: AssistantWriter.
//   - Kapsam dışı: hazır cümle.
public class AssistantTextAnswerer(
    AiClient aiClient,
    AssistantRecentTalk recentTalk,
    AssistantAnswerBuilder recordAnswers,
    AssistantWriter writer,
    MeetingQuestionAnswerer meetingAnswers,
    MeetingListAnswerer meetingLists,
    MeetingTextWriter meetingWriter,
    MeetingPreparer meetingPreparer)
{
    public async Task<AiAnswer<AssistantContent>> AnswerAsync(string text, AppUser user, CancellationToken cancellationToken)
    {
        var numbers = new SensitiveNumbers();
        string safeText = numbers.Hide(text);
        IReadOnlyList<AssistantExchange> previous = await recentTalk.GetAsync(user.Id, numbers, cancellationToken);

        AiAnswer<AssistantReading> answer = await aiClient.GenerateAsync<AssistantReading>(AiJob.Assistant, user.CompanyId,
            new AiGenerationRequest(AssistantPrompts.Reading,
                AssistantPrompts.WriteMessage(safeText, user.FullName, previous), "message_reading", ReadingSchema()),
            cancellationToken: cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        AssistantReading reading = answer.Value!;

        switch (reading.Intent)
        {
            case AssistantIntent.Meetings:
                return await meetingAnswers.AnswerAsync(ToMeetingRequest(reading, safeText, previous, user), cancellationToken);
            case AssistantIntent.MeetingWriting:
                return await meetingWriter.WriteAsync(ToMeetingRequest(reading, safeText, previous, user), numbers, cancellationToken);
            case AssistantIntent.MeetingPreparation:
                return await meetingPreparer.PrepareAsync(ToMeetingRequest(reading, safeText, previous, user), cancellationToken);
            case AssistantIntent.MeetingAgenda:
                return await meetingPreparer.WriteAgendaAsync(ToMeetingRequest(reading, safeText, previous, user), cancellationToken);
            case AssistantIntent.WritingHelp:
                return await writer.WriteAsync(safeText, previous, numbers, user, cancellationToken);
            default:
                return new AiAnswer<AssistantContent>(await AnswerByCodeAsync(reading, user, cancellationToken), null);
        }
    }

    // Cevabı yapay zekâ yazmaz
    private async Task<AssistantContent> AnswerByCodeAsync(AssistantReading reading, AppUser user, CancellationToken cancellationToken)
    {
        MeetingPeriod period = MeetingPeriod.Parse(reading.From, reading.To);

        switch (reading.Intent)
        {
            case AssistantIntent.MeetingDecisions: return await meetingLists.ListDecisionsAsync(period, cancellationToken);
            case AssistantIntent.OpenIssues: return await meetingLists.ListOpenIssuesAsync(period, cancellationToken);
            case AssistantIntent.LastMeeting: return await recordAnswers.BuildAsync(AssistantQuestion.LastMeeting, user, cancellationToken);
            case AssistantIntent.MyLeaveBalance: return await recordAnswers.BuildAsync(AssistantQuestion.LeaveBalance, user, cancellationToken);
            case AssistantIntent.MyTasks: return await recordAnswers.BuildAsync(AssistantQuestion.WeekTasks, user, cancellationToken);
            case AssistantIntent.OnLeaveToday: return await recordAnswers.BuildAsync(AssistantQuestion.OnLeaveToday, user, cancellationToken);
            default: return AssistantTexts.ForIntent(reading.Intent, user.FirstName);
        }
    }

    // Önceki konuşma yoksa kişinin kendi cümlesi kullanılır: yapay zekânın yeniden yazması gerekmez
    private static MeetingRequest ToMeetingRequest(
        AssistantReading reading, string safeText, IReadOnlyList<AssistantExchange> previous, AppUser user)
    {
        string message = previous.Count == 0 || string.IsNullOrWhiteSpace(reading.Question) ? safeText : reading.Question;
        string search = string.IsNullOrWhiteSpace(reading.Search) ? message : reading.Search;

        return new MeetingRequest(message, search, user);
    }

    private static JsonObject ReadingSchema()
    {
        return AiSchema.ObjectOf(
            ("intent", AiSchema.OneOf<AssistantIntent>()),
            ("question", AiSchema.Text()),
            ("search", AiSchema.Text()),
            ("from", AiSchema.Text()),
            ("to", AiSchema.Text()));
    }
}