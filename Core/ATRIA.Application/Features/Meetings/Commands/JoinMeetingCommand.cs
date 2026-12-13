using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// "Katıl": içerideyse ya da davetliyse bilet döner; değilse katılma isteği gönderilir ve bekleme odasına düşer.
public record JoinMeetingCommand(Guid MeetingId) : IRequest<BaseResult<MeetingJoinResult>>;