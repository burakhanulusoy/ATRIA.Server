using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Queries;

// Onayımı bekleyen toplantı görevleri (eskiden yeniye). Sayaç: listenin uzunluğu.
public record GetTaskApprovalsQuery : IRequest<BaseResult<List<TaskApprovalResult>>>;