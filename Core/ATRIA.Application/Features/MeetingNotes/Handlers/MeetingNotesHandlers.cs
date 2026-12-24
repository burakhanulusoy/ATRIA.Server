using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Commands;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Queries;
using ATRIA.Application.Features.MeetingNotes.Results;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.MeetingNotes.Handlers;

public class GetMeetingNotesHandler(MeetingAccessService meetingAccess, MeetingNotesStateBuilder stateBuilder)
    : IRequestHandler<GetMeetingNotesQuery, BaseResult<MeetingNotesResult>>
{
    public async Task<BaseResult<MeetingNotesResult>> Handle(GetMeetingNotesQuery request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingNotesResult>();
        }

        return BaseResult<MeetingNotesResult>.Success(await stateBuilder.BuildAsync(access, cancellationToken));
    }
}

public class StartMeetingNotesHandler(
    MeetingAccessService meetingAccess,
    CompanyAiAccess aiAccess,
    MeetingNotesControl control,
    MeetingNotesStateBuilder stateBuilder) : IRequestHandler<StartMeetingNotesCommand, BaseResult<MeetingNotesResult>>
{
    public async Task<BaseResult<MeetingNotesResult>> Handle(StartMeetingNotesCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingNotesResult>();
        }

        Meeting meeting = access.Meeting;
        CompanyAiState? ai = await aiAccess.GetAsync(meeting.CompanyId, cancellationToken);
        MeetingNoteSession? session = await control.FindAsync(meeting.Id);

        string? error = FindError(meeting, ai, session, request.NoticeVersion);
        if (error is not null)
        {
            return BaseResult<MeetingNotesResult>.Conflict(error);
        }

        // Çift tıklama: zaten açıksa sadece durum döner
        if (session?.IsActive != true)
        {
            await control.StartAsync(meeting, session, access.Viewer.UserId, cancellationToken);
        }

        return BaseResult<MeetingNotesResult>.Success(await stateBuilder.BuildAsync(access, cancellationToken));
    }

    private static string? FindError(Meeting meeting, CompanyAiState? ai, MeetingNoteSession? session, int noticeVersion)
    {
        if (!MeetingNotesPolicy.IsVisible(meeting, ai))
        {
            return meeting.Type == MeetingType.Secret ? MeetingNotesTexts.SecretMeeting : MeetingNotesTexts.AiClosed;
        }

        if (!MeetingNotesPolicy.HasAllowance(ai!, session))
        {
            return MeetingNotesTexts.LimitReached(ai!.RenewsOn);
        }

        return noticeVersion == MeetingNotesNotice.CurrentVersion ? null : MeetingNotesTexts.NoticeChanged;
    }
}

// O ana kadar konuşulanlar özete girer; toplantı sürerken yeniden başlatılabilir
public class StopMeetingNotesHandler(
    MeetingAccessService meetingAccess,
    MeetingNotesControl control,
    MeetingNotesStateBuilder stateBuilder) : IRequestHandler<StopMeetingNotesCommand, BaseResult<MeetingNotesResult>>
{
    public async Task<BaseResult<MeetingNotesResult>> Handle(StopMeetingNotesCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingNotesResult>();
        }

        await control.StopAsync(access.Meeting, MeetingNoteStopReason.StoppedByOwner, cancellationToken);
        return BaseResult<MeetingNotesResult>.Success(await stateBuilder.BuildAsync(access, cancellationToken));
    }
}

// "Not alma devam etsin mi?" sorusuna "Devam et"
public class ContinueMeetingNotesHandler(
    MeetingAccessService meetingAccess,
    MeetingNotesControl control,
    MeetingNotesStateBuilder stateBuilder) : IRequestHandler<ContinueMeetingNotesCommand, BaseResult<MeetingNotesResult>>
{
    public async Task<BaseResult<MeetingNotesResult>> Handle(ContinueMeetingNotesCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingNotesResult>();
        }

        MeetingNoteSession? session = await control.FindAsync(access.Meeting.Id);
        if (session?.IsActive != true)
        {
            return BaseResult<MeetingNotesResult>.Conflict(MeetingNotesTexts.NotActive);
        }

        if (session.ContinueAskedAt is not null)
        {
            await control.ContinueAsync(access.Meeting, session, cancellationToken);
        }

        return BaseResult<MeetingNotesResult>.Success(await stateBuilder.BuildAsync(access, cancellationToken));
    }
}

// Kişinin KENDİ sesi için cevabı: "Kabul ediyorum", "İstemiyorum", "Vazgeçtim", "Notlara katıl"
public class DecideMeetingNotesHandler(
    MeetingAccessService meetingAccess,
    MeetingNotesControl control,
    MeetingNoteConsents consents,
    MeetingNotesStateBuilder stateBuilder,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<DecideMeetingNotesCommand, BaseResult<MeetingNotesResult>>
{
    public async Task<BaseResult<MeetingNotesResult>> Handle(DecideMeetingNotesCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingNotesResult>();
        }

        // Not alma o an durmuş olabilir; kişi yine de fikrini değiştirebilir, yeniden başlayınca geçerli olur
        if (await control.FindAsync(access.Meeting.Id) is null)
        {
            return BaseResult<MeetingNotesResult>.Conflict(MeetingNotesTexts.NeverStarted);
        }

        bool accepted = request.Accepted!.Value;
        if (accepted && request.NoticeVersion != MeetingNotesNotice.CurrentVersion)
        {
            return BaseResult<MeetingNotesResult>.Conflict(MeetingNotesTexts.NoticeChanged);
        }

        Guid userId = access.Viewer.UserId;
        MeetingNoteDecision current = (await consents.GetCurrentAsync(access.Meeting.Id)).GetValueOrDefault(userId);
        MeetingNoteDecision next = FindNext(current, accepted);

        if (next != current)
        {
            consents.Record(access.Meeting, userId, next);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await NotifyAsync(access.Meeting, userId);
        }

        return BaseResult<MeetingNotesResult>.Success(await stateBuilder.BuildAsync(access, cancellationToken));
    }

    // Kabul etmişken "hayır" demek vazgeçmektir; vazgeçmiş kişinin ikinci "hayır"ı bir şey değiştirmez
    private static MeetingNoteDecision FindNext(MeetingNoteDecision current, bool accepted)
    {
        if (accepted)
        {
            return MeetingNoteDecision.Accepted;
        }

        return current is MeetingNoteDecision.Accepted or MeetingNoteDecision.Withdrawn
            ? MeetingNoteDecision.Withdrawn
            : MeetingNoteDecision.Declined;
    }

    // Kişinin kendi sekmelerine; yöneticiye SADECE sayı görünüyorsa. Az kişili toplantıda sinyalin kendisi bile
    // "biri vazgeçti" bilgisini ele verirdi.
    private async Task NotifyAsync(Meeting meeting, Guid userId)
    {
        bool ownerSeesCount = MeetingNotesStateBuilder.PeopleInRoom(meeting).Count >= MeetingNotesLimits.MinPeopleForCount;
        await notifications.NotesChangedAsync(meeting, ownerSeesCount ? [userId, meeting.OwnerId] : [userId]);
    }
}