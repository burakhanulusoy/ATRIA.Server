using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Handlers;

public class GetMeetingHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    IMeetingReadService meetingReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMeetingQuery, BaseResult<MeetingDetailResult>>
{
    public async Task<BaseResult<MeetingDetailResult>> Handle(GetMeetingQuery request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MeetingDetailResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId, m => m.Department, m => m.Owner);
        MeetingParticipant? myParticipant = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == viewer.UserId);

        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, myParticipant))
        {
            return BaseResult<MeetingDetailResult>.NotFound("Toplantı bulunamadı.");
        }

        bool canAdmit = MeetingPolicy.CanAdmit(meeting, viewer, meeting.Department?.ManagerId, myParticipant);
        bool isInside = myParticipant?.Status == MeetingParticipantStatus.Admitted;

        var result = new MeetingDetailResult
        {
            Id = meeting.Id,
            Title = meeting.Title,
            Type = meeting.Type,
            DepartmentName = meeting.Department?.Name,
            OwnerId = meeting.OwnerId,
            OwnerName = meeting.Owner.FullName,
            Status = meeting.Status,
            Capacity = meeting.Capacity,
            StartedAt = meeting.StartedAt,
            MyStatus = myParticipant?.Status,
            IsOwner = meeting.OwnerId == viewer.UserId,
            CanAdmit = canAdmit,
            CanInvite = MeetingPolicy.CanInvite(meeting, viewer)
        };

        // Kişi listeleri: içeridekiler ve kabul edebilenler görür; listeyi dışarıdan bakan biri görmez
        if (isInside || canAdmit)
        {
            IReadOnlyList<MeetingParticipantRow> rows = await meetingReadService.GetParticipantsAsync(meeting.Id, cancellationToken);
            List<MeetingParticipantResult> people = mapper.Map<List<MeetingParticipantResult>>(rows);

            result.Participants = people.Where(p => p.Status == MeetingParticipantStatus.Admitted).ToList();
            result.Invited = people.Where(p => p.Status == MeetingParticipantStatus.Invited).ToList();

            // Bekleme odası sadece kabul edebilenlere
            if (canAdmit)
            {
                result.Requests = people.Where(p => p.Status == MeetingParticipantStatus.Requested).ToList();
            }
        }

        return BaseResult<MeetingDetailResult>.Success(result);
    }
}