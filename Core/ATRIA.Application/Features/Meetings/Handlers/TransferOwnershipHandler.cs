using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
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
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<TransferOwnershipCommand, BaseResult<bool>>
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

        access.Meeting.OwnerId = request.UserId;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Herkesin ekranında yönetici değişsin; yeni yöneticiye yönetim düğmeleri gelsin
        await notifications.MeetingsChangedAsync(access.Meeting);

        return BaseResult<bool>.Success(true);
    }
}