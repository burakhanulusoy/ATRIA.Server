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
//   - Belli bir konu: MeetingQuestionAnswerer, sadece soranın görebildiği özetlerden.
//   - Bir dönemin kararları, açık konular, son toplantı: MeetingListAnswerer, özetlerden kodla.
//   - Kapsam dışı: hazır cümle.
public class AssistantTextAnswerer(
    AiClient aiClient,
    AssistantRecentTalk recentTalk,
    AssistantAnswerBuilder recordAnswers,
    MeetingQuestionAnswerer meetingAnswers,
    MeetingListAnswerer meetingLists)
{
    public async Task<AiAnswer<AssistantContent>> AnswerAsync(string text, AppUser user, CancellationToken cancellationToken)
    {
        string safeText = SensitiveNumbers.Hide(text).Text;
        IReadOnlyList<AssistantExchange> previous = await recentTalk.GetAsync(user.Id, cancellationToken);

        AiAnswer<AssistantReading> answer = await aiClient.GenerateAsync<AssistantReading>(AiJob.Assistant, user.CompanyId,
            new AiGenerationRequest(AssistantPrompts.Reading,
                AssistantPrompts.WriteMessage(safeText, user.FullName, previous), "message_reading", ReadingSchema()),
            cancellationToken: cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        AssistantReading reading = answer.Value!;
        MeetingPeriod period = MeetingPeriod.Parse(reading.From, reading.To);

        switch (reading.Intent)
        {
            case AssistantIntent.Meetings:
                // Önceki konuşma yoksa kişinin kendi cümlesi kullanılır: yapay zekânın yeniden yazması gerekmez
                string question = previous.Count == 0 || string.IsNullOrWhiteSpace(reading.Question) ? safeText : reading.Question;
                string search = string.IsNullOrWhiteSpace(reading.Search) ? question : reading.Search;
                return await meetingAnswers.AnswerAsync(question, search, user, cancellationToken);
            case AssistantIntent.MeetingDecisions:
                return Answered(await meetingLists.ListDecisionsAsync(period, cancellationToken));
            case AssistantIntent.OpenIssues:
                return Answered(await meetingLists.ListOpenIssuesAsync(period, cancellationToken));
            case AssistantIntent.LastMeeting:
                return Answered(await recordAnswers.BuildAsync(AssistantQuestion.LastMeeting, user, cancellationToken));
            case AssistantIntent.MyLeaveBalance:
                return Answered(await recordAnswers.BuildAsync(AssistantQuestion.LeaveBalance, user, cancellationToken));
            case AssistantIntent.MyTasks:
                return Answered(await recordAnswers.BuildAsync(AssistantQuestion.WeekTasks, user, cancellationToken));
            case AssistantIntent.OnLeaveToday:
                return Answered(await recordAnswers.BuildAsync(AssistantQuestion.OnLeaveToday, user, cancellationToken));
            default:
                return Answered(AssistantTexts.ForIntent(reading.Intent, user.FirstName));
        }
    }

    private static AiAnswer<AssistantContent> Answered(AssistantContent content)
    {
        return new AiAnswer<AssistantContent>(content, null);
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