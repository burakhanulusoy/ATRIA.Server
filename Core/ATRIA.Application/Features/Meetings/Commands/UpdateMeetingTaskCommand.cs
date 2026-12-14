using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Görevi düzenle ya da başkasına ver (sadece yönetici, toplantı sürerken). Görev tekrar onaya düşer.
// Reddedilmiş görev hiçbir şey değiştirilmeden gönderilirse "tekrar sor" anlamına gelir.
public record UpdateMeetingTaskCommand(Guid MeetingId, Guid TaskId, Guid AssigneeId, string Title, string? Note, DateOnly DueDate) : IRequest<BaseResult<Guid>>;