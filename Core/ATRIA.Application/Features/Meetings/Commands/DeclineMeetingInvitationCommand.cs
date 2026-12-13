using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Davet edilen kişi daveti reddeder; yöneticiye bildirim gider
public record DeclineMeetingInvitationCommand(Guid MeetingId) : IRequest<BaseResult<bool>>;