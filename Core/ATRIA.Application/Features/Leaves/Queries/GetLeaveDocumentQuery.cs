using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

public record GetLeaveDocumentQuery(Guid LeaveRequestId) : IRequest<BaseResult<LeaveDocumentLinkResult>>;