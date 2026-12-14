using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// El kaldırma LiveKit'te tutulur (kişinin "hand" özelliği): odadaki herkes ve sonradan giren görür, veritabanına yazılmaz.
// Neden API üzerinden? Tarayıcıya kendi özelliklerini değiştirme izni verilseydi adını da değiştirebilirdi (LiveKitService).
// Emoji tepkileri ise API'ye hiç gelmez: tarayıcı LiveKit'in veri kanalıyla odaya gönderir, kalıcı izi olmaz.
public class SetHandRaisedHandler(
    MeetingAccessService meetingAccess,
    ILiveKitService liveKit) : IRequestHandler<SetHandRaisedCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(SetHandRaisedCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        if (!access.Me.IsConnected)
        {
            return BaseResult<bool>.Conflict("Odaya bağlı değilsiniz.");
        }

        await liveKit.SetHandRaisedAsync(MeetingRoomNames.For(access.Meeting.Id), access.Viewer.UserId, request.Raised, cancellationToken);
        return BaseResult<bool>.Success(request.Raised);
    }
}