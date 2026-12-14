using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Yönetici kişiye "mikrofonunu açar mısın?" der (mikrofonu uzaktan açmak yok)
public record AskToUnmuteCommand(Guid MeetingId, Guid UserId) : IRequest<BaseResult<bool>>;