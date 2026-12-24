using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Results;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Services;

// Not almanın durumunu bakan kişiye göre hazırlar. Kimin kabul edip etmediği HİÇBİR yerde dönmez.
public class MeetingNotesStateBuilder(
    MeetingNotesControl control,
    MeetingNoteConsents consents,
    CompanyAiAccess aiAccess)
{
    public async Task<MeetingNotesResult> BuildAsync(MeetingAccess access, CancellationToken cancellationToken)
    {
        Meeting meeting = access.Meeting;
        CompanyAiState? ai = await aiAccess.GetAsync(meeting.CompanyId, cancellationToken);

        if (!MeetingNotesPolicy.IsVisible(meeting, ai))
        {
            return new MeetingNotesResult(false, false, null, null, null, false, null, MeetingNotesTexts.Notice());
        }

        MeetingNoteSession? session = await control.FindAsync(meeting.Id);
        IReadOnlyDictionary<Guid, MeetingNoteDecision> decisions = await consents.GetCurrentAsync(meeting.Id);

        bool isActive = session?.IsActive == true;
        MeetingNoteDecision? myDecision = decisions.TryGetValue(access.Viewer.UserId, out MeetingNoteDecision mine) ? mine : null;

        return new MeetingNotesResult(
            IsVisible: true,
            isActive,
            isActive ? session!.StartedAt : null,
            session?.StopReason,
            myDecision,
            ShouldAsk: isActive && myDecision is null,
            MeetingPolicy.CanManage(meeting, access.Viewer) ? BuildOwnerView(meeting, ai!, session, decisions) : null,
            MeetingNotesTexts.Notice());
    }

    private static MeetingNotesOwnerView BuildOwnerView(
        Meeting meeting, CompanyAiState ai, MeetingNoteSession? session, IReadOnlyDictionary<Guid, MeetingNoteDecision> decisions)
    {
        bool isActive = session?.IsActive == true;
        bool hasAllowance = MeetingNotesPolicy.HasAllowance(ai, session);

        List<Guid> inRoom = PeopleInRoom(meeting);
        bool showCount = isActive && inRoom.Count >= MeetingNotesLimits.MinPeopleForCount;
        int acceptedCount = inRoom.Count(id => decisions.GetValueOrDefault(id) == MeetingNoteDecision.Accepted);

        return new MeetingNotesOwnerView(
            CanStart: !isActive && hasAllowance,
            hasAllowance ? null : MeetingNotesTexts.LimitReached(ai.RenewsOn),
            isActive ? session!.ContinueAskedAt + MeetingNotesLimits.AnswerWithin : null,
            showCount ? acceptedCount : null,
            showCount ? inRoom.Count : null);
    }

    public static List<Guid> PeopleInRoom(Meeting meeting)
    {
        return meeting.Participants
            .Where(p => p.Status == MeetingParticipantStatus.Admitted && p.IsConnected)
            .Select(p => p.UserId)
            .ToList();
    }
}