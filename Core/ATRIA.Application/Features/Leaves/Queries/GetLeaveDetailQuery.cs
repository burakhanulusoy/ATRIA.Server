using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// Talep detayı: adımlar, ret gerekçesi, bakiye ve ekrandaki düğmelerin izinleri
public record GetLeaveDetailQuery(Guid LeaveRequestId) : IRequest<BaseResult<LeaveDetailResult>>;
