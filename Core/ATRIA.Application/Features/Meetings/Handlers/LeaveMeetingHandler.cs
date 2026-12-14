using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Bilerek ayrılan yönetici için 60 saniye beklemek anlamsız: yöneticilik hemen sıradakine geçer.
// Yönetici değilse bir şey yapılmaz; ayrılma kaydını (süre, "Toplantıda" durumu) her zamanki gibi webhook yazar.
// Odada başka kimse yoksa yöneticilik değişmez: oda boş kalırsa 5 dakika sonra kapanır, yönetici dönerse yine yöneticidir.
public class LeaveMeetingHandler(
    MeetingAccessService meetingAccess,
    MeetingOwnershipService ownership) : IRequestHandler<LeaveMeetingCommand, BaseResult<Guid?>>
{
    public async Task<BaseResult<Guid?>> Handle(LeaveMeetingCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<Guid?>();
        }

        if (!MeetingPolicy.CanManage(access.Meeting, access.Viewer))
        {
            return BaseResult<Guid?>.Success(null);
        }

        Guid? newOwnerId = await ownership.HandOverAsync(access.Meeting, MeetingOwnerChangeReason.OwnerLeft, cancellationToken);
        return BaseResult<Guid?>.Success(newOwnerId);
    }
}