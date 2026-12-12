using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// "İzin onayları" sol listesi: SENİN onayını bekleyen talepler. İK departmana göre süzebilir.
public record GetPendingApprovalsQuery(Guid? DepartmentId) : IRequest<BaseResult<List<LeaveApprovalItemResult>>>;
