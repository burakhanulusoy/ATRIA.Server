using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Mikrofonu uzaktan açmak yok (gizlilik): kişiye "Zeynep mikrofonunu açmanı istiyor" bildirimi gider,
// açıp açmamak kişiye kalır.
public class AskToUnmuteHandler(
    MeetingAccessService meetingAccess,
    MeetingNotificationService notifications) : IRequestHandler<AskToUnmuteCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(AskToUnmuteCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        if (request.UserId == access.Viewer.UserId)
        {
            return BaseResult<bool>.Fail("Kendi mikrofonunuzu kendiniz açabilirsiniz.");
        }

        MeetingParticipant? target = access.Meeting.Participants.FirstOrDefault(p => p.UserId == request.UserId);
        if (target is null || target.Status != MeetingParticipantStatus.Admitted || !target.IsConnected)
        {
            return BaseResult<bool>.Conflict("Bu kişi şu an toplantıda değil.");
        }

        await notifications.UnmuteRequestedAsync(access.Meeting, request.UserId, access.Viewer.FullName);
        return BaseResult<bool>.Success(true);
    }
}