using ATRIA.Application.Base;
using ATRIA.Application.Features.MeetingSummaries.Results;
using MediatR;

namespace ATRIA.Application.Features.MeetingSummaries.Queries;

public record GetMeetingSummaryQuery(Guid MeetingId) : IRequest<BaseResult<MeetingSummaryPageResult>>;