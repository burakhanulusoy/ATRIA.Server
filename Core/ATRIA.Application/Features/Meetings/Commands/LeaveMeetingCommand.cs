using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// "Ayrıl" (Angular odadan çıkmadan hemen önce çağırır). Yöneticiyse yöneticilik HEMEN sıradakine geçer.
// Cevap: yeni yöneticinin Id'si (devir olmadıysa null).
public record LeaveMeetingCommand(Guid MeetingId) : IRequest<BaseResult<Guid?>>;