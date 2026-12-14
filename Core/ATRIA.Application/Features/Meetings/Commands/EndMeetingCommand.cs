using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantıyı HERKES İÇİN bitir (sadece yönetici). Oda kapanır, içerideki herkes çıkar.
public record EndMeetingCommand(Guid MeetingId) : IRequest<BaseResult<bool>>;