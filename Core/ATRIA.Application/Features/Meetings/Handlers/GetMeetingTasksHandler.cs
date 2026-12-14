using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantının görev listesi (içerideki herkes). Kim neyi görür kuralı MeetingTaskRules.ToResult'ta.
public class GetMeetingTasksHandler(
    MeetingAccessService meetingAccess,
    IMeetingReadService meetingReadService) : IRequestHandler<GetMeetingTasksQuery, BaseResult<List<MeetingTaskResult>>>
{
    public async Task<BaseResult<List<MeetingTaskResult>>> Handle(GetMeetingTasksQuery request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<List<MeetingTaskResult>>();
        }

        bool isOwner = MeetingPolicy.CanManage(access.Meeting, access.Viewer);
        IReadOnlyList<MeetingTaskRow> rows = await meetingReadService.GetMeetingTasksAsync(access.Meeting.Id, cancellationToken);

        List<MeetingTaskResult> results = rows
            .Select(row => MeetingTaskRules.ToResult(row, access.Viewer.UserId, isOwner))
            .ToList();

        return BaseResult<List<MeetingTaskResult>>.Success(results);
    }
}