using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Bekleme odasındaki isteği kabul (Admit = true) ya da reddet
public record DecideJoinRequestCommand(Guid MeetingId, Guid UserId, bool Admit) : IRequest<BaseResult<bool>>;