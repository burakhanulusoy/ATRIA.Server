using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Kişi kabul ettiği görevin iptalini ister (gerekçe zorunlu). Yönetici kabul ederse görev kaldırılır.
public record RequestMeetingTaskCancelCommand(Guid MeetingId, Guid TaskId, string Reason) : IRequest<BaseResult<bool>>;