using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantı sırasında davet (sadece yönetici). Başka departmandan kişi de davet edilebilir.
// Zaten içeride ya da davetli olanlar atlanır; bekleyen, reddedilen ya da çıkarılan biri davet edilirse
// davetli olur (yöneticinin kararı) ve bekleme odasına girmeden katılabilir.
public class InviteToMeetingHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    IUserReadService userReadService,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<InviteToMeetingCommand, BaseResult<int>>
{
    public async Task<BaseResult<int>> Handle(InviteToMeetingCommand request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<int>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId);
        MeetingParticipant? myParticipant = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == viewer.UserId);

        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, myParticipant))
        {
            return BaseResult<int>.NotFound("Toplantı bulunamadı.");
        }

        if (!MeetingPolicy.CanInvite(meeting, viewer))
        {
            return BaseResult<int>.Forbidden("Davet etmeyi toplantının yöneticisi yapabilir.");
        }

        if (meeting.Status != MeetingStatus.Live)
        {
            return BaseResult<int>.Conflict("Bu toplantı bitti.");
        }

        List<Guid> userIds = request.UserIds.Distinct().Where(id => id != viewer.UserId).ToList();
        if (userIds.Count == 0)
        {
            return BaseResult<int>.Fail("UserIds", "Davet edilecek kişiyi seçin.", ErrorType.Validation);
        }

        IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(viewer.CompanyId, userIds, cancellationToken);
        int validCount = cards.Count(c => c.Status == AccountStatus.Active || c.Status == AccountStatus.PendingFirstLogin);
        if (validCount != userIds.Count)
        {
            return BaseResult<int>.NotFound("Davet edilen kişilerden bazıları bulunamadı.");
        }

        var newlyInvited = new List<Guid>();
        foreach (Guid userId in userIds)
        {
            // Takip edilen kayıt (GetFirstAsync): üzerinde değişiklik yapılabilir. En fazla 49 kişi, döngü sorun değil.
            MeetingParticipant? existing = await participantRepository.GetFirstAsync(p =>
                p.MeetingId == meeting.Id && p.UserId == userId);

            if (existing is null)
            {
                participantRepository.Add(new MeetingParticipant
                {
                    CompanyId = viewer.CompanyId,
                    MeetingId = meeting.Id,
                    UserId = userId,
                    Status = MeetingParticipantStatus.Invited,
                    InvitedById = viewer.UserId
                });
                newlyInvited.Add(userId);
            }
            else if (existing.Status != MeetingParticipantStatus.Admitted && existing.Status != MeetingParticipantStatus.Invited)
            {
                existing.Status = MeetingParticipantStatus.Invited;
                existing.InvitedById = viewer.UserId;
                newlyInvited.Add(userId);
            }
        }

        if (newlyInvited.Count == 0)
        {
            return BaseResult<int>.Success(0);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Gizli toplantı artık bu kişilerin listesinde de görünsün
        if (meeting.Type == MeetingType.Secret)
        {
            await notifications.MeetingsChangedAsync(meeting);
        }
        await notifications.InvitedAsync(meeting, newlyInvited, viewer.FullName);

        return BaseResult<int>.Success(newlyInvited.Count);
    }
}