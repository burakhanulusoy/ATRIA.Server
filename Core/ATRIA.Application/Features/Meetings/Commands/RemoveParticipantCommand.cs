using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Kişiyi toplantıdan çıkar. Tekrar istek gönderemez; yönetici yeniden davet ederse dönebilir.
public record RemoveParticipantCommand(Guid MeetingId, Guid UserId) : IRequest<BaseResult<bool>>;