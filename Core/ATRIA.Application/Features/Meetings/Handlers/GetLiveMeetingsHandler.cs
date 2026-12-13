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

public class GetLiveMeetingsHandler(
    UserManager<AppUser> userManager,
    IMeetingReadService meetingReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetLiveMeetingsQuery, BaseResult<List<LiveMeetingResult>>>
{
    public async Task<BaseResult<List<LiveMeetingResult>>> Handle(GetLiveMeetingsQuery request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<List<LiveMeetingResult>>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Görünürlük kuralı sorguda (MeetingPolicy.CanSee ile aynı)
        IReadOnlyList<LiveMeetingRow> rows = await meetingReadService.GetVisibleLiveMeetingsAsync(
            viewer.UserId, viewer.DepartmentId, viewer.IsManager, cancellationToken);

        var results = new List<LiveMeetingResult>();
        foreach (LiveMeetingRow row in rows)
        {
            LiveMeetingResult result = mapper.Map<LiveMeetingResult>(row);

            // Düğme: içeride/davetliyse "Katıl"; değilse (gizli olmayan toplantıda) "Katılma isteği gönder".
            // Zaten bekliyorsa ya da çıkarıldıysa ikisi de kapalı.
            result.CanJoinDirectly = row.MyStatus == MeetingParticipantStatus.Admitted || row.MyStatus == MeetingParticipantStatus.Invited;
            result.CanRequest = row.Type != MeetingType.Secret
                && (row.MyStatus is null || row.MyStatus == MeetingParticipantStatus.Rejected);

            results.Add(result);
        }

        return BaseResult<List<LiveMeetingResult>>.Success(results);
    }
}