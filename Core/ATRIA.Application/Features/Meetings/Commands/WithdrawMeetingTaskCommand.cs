using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Görevi kaldır (sadece yönetici, toplantı sürerken; bekleyen, kabul edilmiş ya da reddedilmiş).
// Silinmez: tutanakta "kaldırıldı" olarak kalır.
public record WithdrawMeetingTaskCommand(Guid MeetingId, Guid TaskId) : IRequest<BaseResult<bool>>;