using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Yöneticiliği devret. Sadece ODADAKİ (bağlı) birine: odada olmayan biri bekleme odasını yönetemez.
// Açan kişi (CreatedById) değişmez; tutanakta "açan" ve "son yönetici" ayrı görünür.
public class TransferOwnershipHandler(
    MeetingAccessService meetingAccess,
    MeetingOwnershipService ownership) : IRequestHandler<TransferOwnershipCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(TransferOwnershipCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<bool>();
        }

        if (request.UserId == access.Viewer.UserId)
        {
            return BaseResult<bool>.Fail("Zaten toplantının yöneticisisiniz.");
        }

        MeetingParticipant? target = access.Meeting.Participants.FirstOrDefault(p => p.UserId == request.UserId);
        if (target is null || target.Status != MeetingParticipantStatus.Admitted || !target.IsConnected)
        {
            return BaseResult<bool>.Conflict("Yöneticilik sadece şu an odada olan birine devredilebilir.");
        }

        // Herkesin ekranında yönetici değişir; yeni yöneticiye yönetim düğmeleri gelir
        await ownership.TransferAsync(access.Meeting, request.UserId, MeetingOwnerChangeReason.Transferred, cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}