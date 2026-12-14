using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// "Onaylıyorum" (Accept = true) ya da "Reddet" (gerekçe zorunlu). Sadece görevin sahibi.
public record RespondToMeetingTaskCommand(Guid MeetingId, Guid TaskId, bool Accept, string? Reason) : IRequest<BaseResult<bool>>;