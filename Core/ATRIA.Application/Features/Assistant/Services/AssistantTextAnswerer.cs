using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.MeetingMemories.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.Assistant.Services;

// Yazarak sorulan sorunun cevabı. Yapay zekâ önce sadece sorunun TÜRÜNÜ bulur, sonra:
//   - İzin, görev, bugün kim izinli: cevabı kod yazar, bu bilgiler yapay zekâya gitmez.
//   - Toplantı: MeetingQuestionAnswerer, sadece soranın görebildiği özetlerden.
//   - Kapsam dışı: hazır cümle.
public class AssistantTextAnswerer(AiClient aiClient, AssistantAnswerBuilder recordAnswers, MeetingQuestionAnswerer meetingAnswers)
{
    public async Task<AiAnswer<AssistantContent>> AnswerAsync(string text, AppUser user, CancellationToken cancellationToken)
    {
        string safeText = SensitiveNumbers.Hide(text).Text;

        AiAnswer<AssistantReading> reading = await aiClient.GenerateAsync<AssistantReading>(AiJob.Assistant, user.CompanyId,
            new AiGenerationRequest(AssistantPrompts.Reading, AssistantPrompts.WriteMessage(safeText, user.FullName), "message_reading", ReadingSchema()),
            cancellationToken: cancellationToken);
        if (!reading.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, reading.Failure);
        }

        (AssistantIntent intent, string search) = reading.Value!;
        switch (intent)
        {
            case AssistantIntent.Meetings:
                return await meetingAnswers.AnswerAsync(
                    safeText, string.IsNullOrWhiteSpace(search) ? safeText : search, user, cancellationToken);
            case AssistantIntent.MyLeaveBalance:
                return await FromRecordsAsync(AssistantQuestion.LeaveBalance, user, cancellationToken);
            case AssistantIntent.MyTasks:
                return await FromRecordsAsync(AssistantQuestion.WeekTasks, user, cancellationToken);
            case AssistantIntent.OnLeaveToday:
                return await FromRecordsAsync(AssistantQuestion.OnLeaveToday, user, cancellationToken);
            default:
                return new AiAnswer<AssistantContent>(AssistantTexts.ForIntent(intent, user.FirstName), null);
        }
    }

    private async Task<AiAnswer<AssistantContent>> FromRecordsAsync(
        AssistantQuestion question, AppUser user, CancellationToken cancellationToken)
    {
        return new AiAnswer<AssistantContent>(await recordAnswers.BuildAsync(question, user, cancellationToken), null);
    }

    private static JsonObject ReadingSchema()
    {
        return AiSchema.ObjectOf(("intent", AiSchema.OneOf<AssistantIntent>()), ("search", AiSchema.Text()));
    }
}