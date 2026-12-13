using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Handlers;

public class DeclineMeetingInvitationHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<DeclineMeetingInvitationCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeclineMeetingInvitationCommand request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<bool>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId);
        MeetingParticipant? participant = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == viewer.UserId);

        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, participant))
        {
            return BaseResult<bool>.NotFound("Toplantı bulunamadı.");
        }

        if (participant is null || participant.Status != MeetingParticipantStatus.Invited)
        {
            return BaseResult<bool>.Conflict("Bekleyen bir davetiniz yok.");
        }

        participant.Status = MeetingParticipantStatus.Rejected;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.InvitationDeclinedAsync(meeting, viewer.UserId, viewer.FullName);

        // Gizli toplantı: reddeden kişinin listesinden de düşsün (artık davetli değil)
        if (meeting.Type == MeetingType.Secret)
        {
            await notifications.MeetingsChangedAsync(meeting, [viewer.UserId]);
        }

        return BaseResult<bool>.Success(true);
    }
}