using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// İptal isteğine karar (sadece yönetici): Approve = true ise görev kaldırılır, değilse kişide kalır
public record DecideMeetingTaskCancelCommand(Guid MeetingId, Guid TaskId, bool Approve) : IRequest<BaseResult<bool>>;