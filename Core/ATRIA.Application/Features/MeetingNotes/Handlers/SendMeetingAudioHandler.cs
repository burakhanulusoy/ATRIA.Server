using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Commands;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Results;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.MeetingNotes.Handlers;

// Bir konuşma parçasını yazıya çevirir ve şifreli kaydeder. Ses sadece istek sürerken bellekte durur:
// diske, kuyruğa ve log'a yazılmaz. Yapay zekâ cevap vermezse sesi tarayıcı saklar ve yeniden gönderir.
public class SendMeetingAudioHandler(
    ICurrentUserService currentUser,
    MeetingAudioGate gate,
    IMeetingNotePartStore partStore,
    AiClient aiClient,
    IMessageEncryptor encryptor) : IRequestHandler<SendMeetingAudioCommand, BaseResult<MeetingAudioResult>>
{
    // Son 4 parçanın en az 3'ü bozuksa ses sürekli bozuk sayılır: tek bir öksürükte uyarı çıkmasın
    private const int WatchedParts = 4;
    private const int PoorPartsForWarning = 3;

    public async Task<BaseResult<MeetingAudioResult>> Handle(SendMeetingAudioCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        DateTime now = DateTime.UtcNow;
        DateTime spokenAt = now.AddMilliseconds(-request.StartedAgoMs);
        decimal seconds = WavAudio.ReadSeconds(request.Wav)!.Value;   // Validator kontrol etti

        Meeting? meeting = await gate.FindAllowedMeetingAsync(
            request.MeetingId, userId, request.PartId, spokenAt, seconds, cancellationToken);
        if (meeting is null)
        {
            return Result(MeetingAudioOutcome.Discarded);
        }

        if (request.HasLostSpeech)
        {
            await partStore.MarkSpeechLostAsync(meeting.Id, cancellationToken);
        }

        var part = new MeetingNotePart
        {
            CompanyId = meeting.CompanyId,
            MeetingId = meeting.Id,
            UserId = userId,
            PartId = request.PartId,
            SpokenAt = spokenAt,
            Seconds = seconds,
            Status = MeetingNotePartStatus.Processing,
            AttemptedAt = now
        };

        switch (await partStore.ClaimAsync(part, now - MeetingNotesLimits.AbandonedAfter, cancellationToken))
        {
            case MeetingNotePartClaim.AlreadyFinished: return Result(MeetingAudioOutcome.Saved);
            case MeetingNotePartClaim.InProgress: return Result(MeetingAudioOutcome.TryAgain);
            default: return await TranscribeAsync(part, meeting.Title, request.Wav);
        }
    }

    // Buradan sonra tarayıcı bağlantıyı kesse de iş tamamlanır: istek OpenAI'a gitmiştir, parası ödenmiştir
    private async Task<BaseResult<MeetingAudioResult>> TranscribeAsync(MeetingNotePart part, string topic, byte[] wav)
    {
        IReadOnlyList<string> names = await partStore.GetParticipantNamesAsync(part.MeetingId);
        AiAnswer<AiTranscript> answer = await aiClient.TranscribeAsync(
            part.CompanyId, new AiTranscriptionRequest(wav, topic, names), finishStartedWork: true);

        if (!answer.Succeeded)
        {
            await partStore.MarkWaitingAsync(part.Id);

            // İstek kabul edilmediyse ya da cevap okunamadıysa aynı sesi yeniden göndermek sonucu değiştirmez
            bool isPointless = answer.Failure is AiFailureKind.Rejected or AiFailureKind.UnreadableAnswer;
            return Result(isPointless ? MeetingAudioOutcome.Discarded : MeetingAudioOutcome.TryAgain);
        }

        string text = answer.Value!.Text;
        string? encryptedText = text.Length == 0 ? null : encryptor.Encrypt(text, part.MeetingId);
        await partStore.FinishAsync(part.Id, encryptedText, SoundQualityMeter.Measure(wav).IsPoor);

        IReadOnlyList<bool> unclearFlags = await partStore.GetLastUnclearFlagsAsync(part.MeetingId, part.UserId, WatchedParts);
        return Result(MeetingAudioOutcome.Saved, unclearFlags.Count(isUnclear => isUnclear) >= PoorPartsForWarning);
    }

    private static BaseResult<MeetingAudioResult> Result(MeetingAudioOutcome outcome, bool isSoundPoor = false)
    {
        return BaseResult<MeetingAudioResult>.Success(new MeetingAudioResult(outcome, isSoundPoor));
    }
}