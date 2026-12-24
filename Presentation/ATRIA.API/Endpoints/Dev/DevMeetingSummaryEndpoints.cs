using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Application.Features.MeetingSummaries.Services;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/meeting-summary. Canlıda tanımlanmaz.
public static class DevMeetingSummaryEndpoints
{
    public static void MapDevMeetingSummaryEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/meeting-summary/samples/{number}   (gövde yok; number 1 ile 5 arası)
        // NE YAPAR: Uydurma bir toplantının özetini gerçek özet koduyla çıkarır, yanında ne beklendiğini yazar. Kaydedilmez.
        //           Gerçek kalite için Ai:Provider OpenAi olmalı; masrafı şirketsiz satır olarak yazılır (birkaç sent).
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/meeting-summary/samples/{number:int}", async (
            int number, MeetingSummarizer summarizer, CancellationToken cancellationToken) =>
        {
            if (number < 1 || number > SampleMeetings.All.Count)
            {
                return BaseResult<DevSampleSummaryResult>.NotFound($"1 ile {SampleMeetings.All.Count} arasında bir numara yaz.").ToHttpResult();
            }

            SampleMeeting sample = SampleMeetings.All[number - 1];
            AiAnswer<MeetingSummaryDraft> answer = await summarizer.SummarizeAsync(null, sample.ToTranscript(), cancellationToken);

            return BaseResult<DevSampleSummaryResult>.Success(
                new DevSampleSummaryResult(sample.Title, sample.Expected, answer.Value, answer.Failure)).ToHttpResult();
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.AppOwner);
    }
}

public record DevSampleSummaryResult(string Title, IReadOnlyList<string> Expected, MeetingSummaryDraft? Summary, AiFailureKind? Failure);