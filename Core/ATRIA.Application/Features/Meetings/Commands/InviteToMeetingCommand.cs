using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantı sırasında davet. Cevap: yeni davet edilen kişi sayısı (zaten içeride ya da davetli olanlar atlanır).
public record InviteToMeetingCommand(Guid MeetingId, List<Guid> UserIds) : IRequest<BaseResult<int>>;