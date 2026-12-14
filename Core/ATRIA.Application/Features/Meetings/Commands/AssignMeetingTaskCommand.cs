using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantıda görev ver (sadece yönetici). DueDate boşsa 5 iş günü sonrası. Cevap: görevin Id'si.
public record AssignMeetingTaskCommand(Guid MeetingId, Guid AssigneeId, string Title, string? Note, DateOnly? DueDate) : IRequest<BaseResult<Guid>>;