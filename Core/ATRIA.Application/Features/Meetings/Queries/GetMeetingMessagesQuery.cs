using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Toplantı sohbetinin tamamı, eskiden yeniye (içerideki herkes; sonradan giren de baştan görür)
public record GetMeetingMessagesQuery(Guid MeetingId) : IRequest<BaseResult<List<MeetingMessageResult>>>;