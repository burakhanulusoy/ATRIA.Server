using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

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


        // POST /api/dev/meeting-summary/samples/{number}/save   (gövde yok; number 1 ile 5 arası)
        // NE YAPAR: Uydurma toplantıyı BİTMİŞ toplantı olarak kaydeder, özetini çıkarır ve aranabilir hâle getirir:
        //           Asistan'a toplantı sorusu gerçek toplantı yapmadan denensin. number kadar gün önce yapılmış görünür.
        //           Katılımcılar: konuşmadaki adı şirkette olan kişiler. Aynı örnek ikinci kez kaydedilmez.
        // KİM: Şirketteki herkes (geliştirmede), kendi şirketine kaydeder.
        app.MapPost("/api/dev/meeting-summary/samples/{number:int}/save", async (
            int number,
            ICurrentUserService currentUser,
            UserManager<AppUser> userManager,
            IRepository<Meeting> meetingRepository,
            IRepository<MeetingSummary> summaryRepository,
            MeetingSummarizer summarizer,
            MeetingSummaryCodec codec,
            IMeetingNotesScheduler scheduler,
            IUnitOfWork unitOfWork,
            CancellationToken cancellationToken) =>
        {
            if (number < 1 || number > SampleMeetings.All.Count)
            {
                return BaseResult<DevSavedSampleResult>.NotFound($"1 ile {SampleMeetings.All.Count} arasında bir numara yaz.").ToHttpResult();
            }

            SampleMeeting sample = SampleMeetings.All[number - 1];
            if (await meetingRepository.AnyAsync(m => m.Title == sample.Title))
            {
                return BaseResult<DevSavedSampleResult>.Conflict("Bu örnek zaten kaydedilmiş.").ToHttpResult();
            }

            MeetingTranscript transcript = sample.ToTranscript();
            Guid companyId = currentUser.CompanyId!.Value;
            List<AppUser> people = userManager.Users
                .Where(u => u.CompanyId == companyId)
                .ToList()
                .Where(u => transcript.Participants.Contains(u.FullName))
                .ToList();
            if (people.Count == 0)
            {
                return BaseResult<DevSavedSampleResult>.Conflict("Konuşmadaki kişilerin hiçbiri bu şirkette yok.").ToHttpResult();
            }

            AiAnswer<MeetingSummaryDraft> answer = await summarizer.SummarizeAsync(null, transcript, cancellationToken);
            if (!answer.Succeeded)
            {
                return BaseResult<DevSavedSampleResult>.Fail($"Yapay zekâ cevap vermedi: {answer.Failure}").ToHttpResult();
            }

            DateTime startedAt = DateTime.UtcNow.AddDays(-number);
            DateTime endedAt = startedAt.AddMinutes(30);
            var meeting = new Meeting
            {
                CompanyId = companyId,
                Title = sample.Title,
                Type = MeetingType.Company,
                CreatedById = people[0].Id,
                OwnerId = people[0].Id,
                Status = MeetingStatus.Ended,
                Capacity = 10,
                StartedAt = startedAt,
                EndedAt = endedAt,
                EndReason = MeetingEndReason.EndedByOwner,
                Participants = people.Select(p => new MeetingParticipant
                {
                    CompanyId = companyId,
                    UserId = p.Id,
                    Status = MeetingParticipantStatus.Admitted,
                    FirstJoinedAt = startedAt,
                    LastJoinedAt = startedAt,
                    LastLeftAt = endedAt,
                    ConnectedSeconds = 1800
                }).ToList()
            };
            MeetingSummaryDraft draft = answer.Value!;

            meetingRepository.Add(meeting);
            summaryRepository.Add(new MeetingSummary
            {
                CompanyId = companyId,
                MeetingId = meeting.Id,
                Status = MeetingSummaryStatus.Ready,
                Content = codec.Write(new MeetingSummaryContent(draft.Overview, draft.Decisions, draft.Topics, draft.OpenIssues, []), meeting.Id),
                ReadyAt = DateTime.UtcNow
            });
            await unitOfWork.SaveChangesAsync(cancellationToken);
            scheduler.ScheduleMemory(companyId, meeting.Id);

            return BaseResult<DevSavedSampleResult>.Success(
                new DevSavedSampleResult(meeting.Id, meeting.Title, people.Select(p => p.FullName).ToList(), draft)).ToHttpResult();
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.CompanyUser);
    }
}

public record DevSavedSampleResult(Guid MeetingId, string Title, IReadOnlyList<string> Participants, MeetingSummaryDraft Summary);

public record DevSampleSummaryResult(string Title, IReadOnlyList<string> Expected, MeetingSummaryDraft? Summary, AiFailureKind? Failure);