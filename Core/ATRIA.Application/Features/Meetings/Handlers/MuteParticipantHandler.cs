using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Cevap: bir şey kapatıldı mı? (false: o yayın zaten kapalıydı ya da hiç açılmamıştı)
// Veritabanına bir şey yazılmaz: kim sessizde, LiveKit'in anlık bilgisi (ekranlar da oradan görür).
public class MuteParticipantHandler(
    MeetingAccessService meetingAccess,
    ILiveKitService liveKit) : IRequestHandler<MuteParticipantCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(MuteParticipantCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        MeetingParticipant? target = access.Meeting.Participants.FirstOrDefault(p => p.UserId == request.UserId);
        if (target is null || target.Status != MeetingParticipantStatus.Admitted || !target.IsConnected)
        {
            return BaseResult<bool>.Conflict("Bu kişi şu an toplantıda değil.");
        }

        bool muted = await liveKit.MuteTrackAsync(MeetingRoomNames.For(access.Meeting.Id), request.UserId, request.Kind, cancellationToken);
        return BaseResult<bool>.Success(muted);
    }
}