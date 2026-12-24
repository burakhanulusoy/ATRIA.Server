using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Jobs;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Hangfire;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/meeting-notes. Canlıda tanımlanmaz. Sayfası: /dev/notes-test.html
public static class DevMeetingNotesEndpoints
{
    public static void MapDevMeetingNotesEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder dev = app.MapGroup("/api/dev/meeting-notes")
            .WithTags("Dev")
            .RequireAuthorization(Policies.CompanyUser);


        // POST /api/dev/meeting-notes/{meetingId}/ask-now   (gövde yok)
        // NE YAPAR: "Not alma devam etsin mi?" sorusunu 2 saat beklemeden sorar. İş kuyruğa girer, birkaç saniye sürer.
        // KİM: Şirketteki herkes (geliştirmede).
        dev.MapPost("/{meetingId:guid}/ask-now", async (
            Guid meetingId, IRepository<MeetingNoteSession> sessionRepository, IBackgroundJobClient jobs) =>
        {
            MeetingNoteSession? session = await sessionRepository.GetFirstAsync(s => s.MeetingId == meetingId);
            if (session is null)
            {
                return BaseResult<bool>.NotFound(MeetingNotesTexts.NeverStarted).ToHttpResult();
            }

            jobs.Enqueue<MeetingNotesContinueJob>(
                job => job.AskAsync(session.CompanyId, meetingId, session.Round, CancellationToken.None));

            return BaseResult<bool>.Success(true).ToHttpResult();
        });


        // POST /api/dev/meeting-notes/sound-check   gövde: WAV dosyasının kendisi (16 kHz, tek kanal, 16 bit)
        // NE YAPAR: Söylediğin cümlenin yazısını, modelin kendine güvenini ve sesin ölçülerini gösterir. Kaydedilmez.
        //           Gerçek modelle denenir (Ai:Provider OpenAi); masrafı şirketsiz satır olarak yazılır.
        // KİM: Şirketteki herkes (geliştirmede).
        dev.MapPost("/sound-check", async (
            HttpRequest request,
            IAiProvider provider,
            AiConfiguration configuration,
            AiUsageWriter usageWriter,
            CancellationToken cancellationToken) =>
        {
            byte[] wav = await request.ReadBytesAsync(WavAudio.ByteCount(MeetingNotesLimits.MaxPartSeconds), cancellationToken);
            if (WavAudio.ReadSeconds(wav) is null)
            {
                return BaseResult<DevSoundCheckResult>.Fail(MeetingNotesTexts.UnreadableAudio).ToHttpResult();
            }

            AiKey? key = await configuration.GetKeyAsync();
            if (key is null)
            {
                return BaseResult<DevSoundCheckResult>.Conflict("Yapay zekâ anahtarı eklenmemiş.").ToHttpResult();
            }

            AiPricedModel model = (await configuration.GetModelsAsync(AiJob.Transcription)).Main;

            try
            {
                AiReply<AiTranscript> reply = await provider.TranscribeAsync(
                    key.Value, model.Name, new AiTranscriptionRequest(wav, "Deneme", [], WithConfidence: true), cancellationToken);
                await usageWriter.WriteAsync(AiJob.Transcription, null, key, model, isFallback: false, reply.Usage);

                return BaseResult<DevSoundCheckResult>.Success(new DevSoundCheckResult(
                    reply.Value.Text, reply.Value.Confidence, SoundQualityMeter.Measure(wav), provider.IsTestMode)).ToHttpResult();
            }
            catch (AiProviderException exception)
            {
                // Rejected: model güven bilgisini desteklemiyor demektir, OpenAI'ın mesajı konsolda yazar
                return BaseResult<DevSoundCheckResult>.Fail($"Yapay zekâ cevap vermedi: {exception.Kind}").ToHttpResult();
            }
        });
    }
}

// Confidence boşsa model güven bilgisi vermemiştir
public record DevSoundCheckResult(string Text, double? Confidence, SoundQuality Sound, bool IsTestMode);