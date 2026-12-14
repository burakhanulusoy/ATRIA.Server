using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

public class GetMeetingMessagesHandler(
    MeetingAccessService meetingAccess,
    IMeetingReadService meetingReadService,
    IMapper mapper) : IRequestHandler<GetMeetingMessagesQuery, BaseResult<List<MeetingMessageResult>>>
{
    public async Task<BaseResult<List<MeetingMessageResult>>> Handle(GetMeetingMessagesQuery request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<List<MeetingMessageResult>>();
        }

        IReadOnlyList<MeetingMessageRow> rows = await meetingReadService.GetMessagesAsync(access.Meeting.Id, cancellationToken);
        return BaseResult<List<MeetingMessageResult>>.Success(mapper.Map<List<MeetingMessageResult>>(rows));
    }
}