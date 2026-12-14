using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Yönetici dışındaki herkesin mikrofonu kapanır. Herkes kendi mikrofonunu yine açabilir.
public class MuteAllHandler(
    MeetingAccessService meetingAccess,
    ILiveKitService liveKit) : IRequestHandler<MuteAllCommand, BaseResult<int>>
{
    public async Task<BaseResult<int>> Handle(MuteAllCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<int>();
        }

        int count = await liveKit.MuteAllMicrophonesAsync(MeetingRoomNames.For(access.Meeting.Id), access.Viewer.UserId, cancellationToken);
        return BaseResult<int>.Success(count);
    }
}