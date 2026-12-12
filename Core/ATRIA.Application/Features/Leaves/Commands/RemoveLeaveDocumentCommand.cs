using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

public record RemoveLeaveDocumentCommand(Guid LeaveRequestId) : IRequest<BaseResult<LeaveRequestResult>>;