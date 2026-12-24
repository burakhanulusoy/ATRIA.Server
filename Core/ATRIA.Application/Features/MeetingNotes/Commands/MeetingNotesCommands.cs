using ATRIA.Application.Base;
using ATRIA.Application.Features.MeetingNotes.Results;
using MediatR;

namespace ATRIA.Application.Features.MeetingNotes.Commands;

// Hepsi güncel durumu döner: ekran ikinci bir istek atmadan yenilenir

public record StartMeetingNotesCommand(Guid MeetingId, int NoticeVersion) : IRequest<BaseResult<MeetingNotesResult>>;

public record StopMeetingNotesCommand(Guid MeetingId) : IRequest<BaseResult<MeetingNotesResult>>;

public record ContinueMeetingNotesCommand(Guid MeetingId) : IRequest<BaseResult<MeetingNotesResult>>;

public record DecideMeetingNotesCommand(Guid MeetingId, bool? Accepted, int? NoticeVersion) : IRequest<BaseResult<MeetingNotesResult>>;