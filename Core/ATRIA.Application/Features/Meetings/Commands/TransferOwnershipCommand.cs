using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Yöneticiliği odadaki başka bir kişiye devret
public record TransferOwnershipCommand(Guid MeetingId, Guid UserId) : IRequest<BaseResult<bool>>;