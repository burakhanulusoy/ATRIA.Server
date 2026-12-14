using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantı sohbetine mesaj (içerideki herkes). Gizli toplantıda toplantı bitince silinir.
public record SendMeetingMessageCommand(Guid MeetingId, string Content) : IRequest<BaseResult<MeetingMessageResult>>;