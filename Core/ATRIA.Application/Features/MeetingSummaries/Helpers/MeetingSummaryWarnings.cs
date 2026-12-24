using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Helpers;

// "Özet neden eksik olabilir?" kuralı TEK yerde
public static class MeetingSummaryWarnings
{
    // Konuşmanın bu kadarı net duyulmadıysa uyarı çıkar: tek bir öksürük için çıkmasın
    private const decimal UnclearShare = 0.05m;

    public static IReadOnlyList<MeetingSummaryWarning> Find(
        Meeting meeting,
        MeetingNoteSession session,
        IReadOnlyDictionary<Guid, MeetingNoteDecision> decisions,
        IReadOnlyList<MeetingSpeechRow> speech)
    {
        var warnings = new List<MeetingSummaryWarning>();

        if (speech.Where(s => s.IsUnclear).Sum(s => s.Seconds) > speech.Sum(s => s.Seconds) * UnclearShare)
        {
            warnings.Add(MeetingSummaryWarning.UnclearSpeech);
        }

        if (session.HasLostSpeech || speech.Any(s => !s.IsFinished))
        {
            warnings.Add(MeetingSummaryWarning.MissingSpeech);
        }

        List<MeetingParticipant> attendees = meeting.Participants.Where(p => p.FirstJoinedAt is not null).ToList();
        if (!attendees.Any(p => IsUnrecorded(p, session, decisions)))
        {
            return warnings;
        }

        if (attendees.Count >= MeetingNotesLimits.MinPeopleForCount)
        {
            warnings.Add(MeetingSummaryWarning.UnrecordedPeople);
        }
        else if (warnings.Count == 0)
        {
            warnings.Add(MeetingSummaryWarning.MayBeIncomplete);
        }

        return warnings;
    }

    // Not alma başladıktan sonra odadaydı ama kabul etmedi, cevap vermedi ya da vazgeçti
    private static bool IsUnrecorded(
        MeetingParticipant participant, MeetingNoteSession session, IReadOnlyDictionary<Guid, MeetingNoteDecision> decisions)
    {
        bool wasThere = participant.LastLeftAt is null || participant.LastLeftAt >= session.CreatedAt;
        return wasThere && decisions.GetValueOrDefault(participant.UserId) != MeetingNoteDecision.Accepted;
    }
}