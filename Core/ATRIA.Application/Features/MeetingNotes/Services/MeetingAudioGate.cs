using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Services;

// "Bu kişinin bu sesi yapay zekâya gidebilir mi?" kararının verildiği TEK yer. HER parçada yeniden sorulur:
//   kişi toplantıda mı -> not alma açık mı -> kendi sesi için kabul etmiş mi -> şirketin yapay zekâsı açık mı
//   -> kabul ettiğinden beri geçen süreden fazla ses göndermiyor mu
// Aylık hakkın dolması engel değildir: süren toplantının notu sonuna kadar alınır.
public class MeetingAudioGate(
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingSummary> summaryRepository,
    MeetingNotesControl control,
    MeetingNoteConsents consents,
    CompanyAiAccess aiAccess,
    IMeetingNotePartStore partStore)
{
    // İnternette geçen süre ve yuvarlama için pay
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(3);

    // Gidebilirse toplantı, gidemezse null
    public async Task<Meeting?> FindAllowedMeetingAsync(
        Guid meetingId, Guid userId, Guid partId, DateTime spokenAt, decimal seconds, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        if (meeting is null || !IsInRoom(meeting, userId, now))
        {
            return null;
        }

        MeetingNoteSession? session = await control.FindAsync(meetingId);
        if (session is null || !IsTakingNotes(session, spokenAt, now))
        {
            return null;
        }
        // Özet çıktıysa geç gelen cümle artık ona giremez
        if (!session.IsActive && await summaryRepository.AnyAsync(s => s.MeetingId == meetingId && s.Status != MeetingSummaryStatus.Preparing))
        {
            return null;
        }

        // Kabul etmeden önce söylediği şey, sonradan kabul etse de alınmaz
        NoteAcceptance? acceptance = await consents.FindAcceptanceAsync(meetingId, userId);
        if (acceptance is null || spokenAt < acceptance.CurrentSince - Tolerance)
        {
            return null;
        }

        if (!MeetingNotesPolicy.IsVisible(meeting, await aiAccess.GetAsync(meeting.CompanyId, cancellationToken)))
        {
            return null;
        }

        decimal sentSeconds = await partStore.GetSecondsAsync(meetingId, userId, partId, cancellationToken);
        decimal possibleSeconds = (decimal)(now - acceptance.FirstAt + Tolerance).TotalSeconds;

        return sentSeconds + seconds <= possibleSeconds ? meeting : null;
    }

    // Az önce ayrılanın son cümlesi yolda olabilir
    private static bool IsInRoom(Meeting meeting, Guid userId, DateTime now)
    {
        MeetingParticipant? participant = meeting.Participants.FirstOrDefault(p =>
            p.UserId == userId && p.Status == MeetingParticipantStatus.Admitted);

        return participant is not null
            && (participant.IsConnected || now - participant.LastLeftAt <= MeetingNotesLimits.LateAudio);
    }

    // Not alma ya da toplantı biterken söylenen son cümle de alınır. Yapay zekâ kapatıldıysa hiçbir şey alınmaz.
    private static bool IsTakingNotes(MeetingNoteSession session, DateTime spokenAt, DateTime now)
    {
        if (session.IsActive)
        {
            return true;
        }

        return session.StopReason != MeetingNoteStopReason.AiClosed
            && spokenAt < session.StoppedAt
            && now - session.StoppedAt <= MeetingNotesLimits.LateAudio;
    }
}