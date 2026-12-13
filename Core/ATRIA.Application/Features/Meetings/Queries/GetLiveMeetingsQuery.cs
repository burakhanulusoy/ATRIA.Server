using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Kişinin görebildiği süren toplantılar
public record GetLiveMeetingsQuery : IRequest<BaseResult<List<LiveMeetingResult>>>;