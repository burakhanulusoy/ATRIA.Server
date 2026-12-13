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

// Bekleme odasındaki isteği kabul ya da reddet.
// Kabulde kişiye bilet VERİLMEZ: SignalR "kabul edildin" der, kişinin ekranı "Katıl"ı kendisi çağırır
// (bilet her zaman kişinin kendi isteğiyle ve kapasite kontrolünden geçerek alınır).
public class DecideJoinRequestHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<DecideJoinRequestCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DecideJoinRequestCommand request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<bool>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Departman: "departman yöneticisi odadaysa o da kabul edebilir" kuralı için
        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId, m => m.Department);
        MeetingParticipant? myParticipant = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == viewer.UserId);

        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, myParticipant))
        {
            return BaseResult<bool>.NotFound("Toplantı bulunamadı.");
        }

        if (!MeetingPolicy.CanAdmit(meeting, viewer, meeting.Department?.ManagerId, myParticipant))
        {
            return BaseResult<bool>.Forbidden("Bekleme odasındaki istekleri toplantının yöneticisi kabul edebilir.");
        }

        if (meeting.Status != MeetingStatus.Live)
        {
            return BaseResult<bool>.Conflict("Bu toplantı bitti.");
        }

        MeetingParticipant? target = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == request.UserId);

        // İki kabul eden aynı anda basarsa ikincisi buraya düşer
        if (target is null || target.Status != MeetingParticipantStatus.Requested)
        {
            return BaseResult<bool>.Conflict("Bu kişinin bekleyen bir isteği yok.");
        }

        target.Status = request.Admit ? MeetingParticipantStatus.Admitted : MeetingParticipantStatus.Rejected;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.JoinRequestDecidedAsync(meeting, request.UserId, request.Admit);

        return BaseResult<bool>.Success(true);
    }
}