using ATRIA.Application.Base;
using ATRIA.Application.Features.MeetingNotes.Results;
using MediatR;

namespace ATRIA.Application.Features.MeetingNotes.Queries;

public record GetMeetingNotesQuery(Guid MeetingId) : IRequest<BaseResult<MeetingNotesResult>>;