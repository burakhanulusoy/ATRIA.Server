using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Tutanak paneli. Kim görür ve ne kadarını görür: MeetingHistoryPolicy (14 Aralık 2026 kararları).
public class GetMeetingMinutesHandler(
    MeetingHistoryAccess historyAccess,
    MeetingMinutesBuilder minutesBuilder) : IRequestHandler<GetMeetingMinutesQuery, BaseResult<MeetingMinutesResult>>
{
    public async Task<BaseResult<MeetingMinutesResult>> Handle(GetMeetingMinutesQuery request, CancellationToken cancellationToken)
    {
        MeetingMinutesAccess access = await historyAccess.LoadEndedMeetingAsync(request.Id);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingMinutesResult>();
        }

        MeetingMinutesResult minutes = await minutesBuilder.BuildAsync(access.Meeting, access.Viewer, cancellationToken);
        return BaseResult<MeetingMinutesResult>.Success(minutes);
    }
}