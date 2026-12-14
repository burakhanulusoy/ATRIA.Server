using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Application.Features.WorkTasks.Services;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// Onayımı bekleyen görevler. Şirketin onay bekleyen görevleri tek sorguda okunur, onaylayıcı kuralı bellekte uygulanır
// (onaylayıcı veritabanında tutulmaz: yönetici değişince liste kendiliğinden doğru kişiye geçer).
public class GetTaskApprovalsHandler(
    IWorkTaskReadService taskReadService,
    TaskApproverResolver approverResolver,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetTaskApprovalsQuery, BaseResult<List<TaskApprovalResult>>>
{
    public async Task<BaseResult<List<TaskApprovalResult>>> Handle(GetTaskApprovalsQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        IReadOnlyList<TaskApprovalRow> rows = await taskReadService.GetAwaitingApprovalTasksAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return BaseResult<List<TaskApprovalResult>>.Success([]);
        }

        TaskApproverDirectory directory = await approverResolver.LoadAsync(companyId, rows.Select(r => r.AssignedById), cancellationToken);

        List<TaskApprovalRow> mine = rows
            .Where(r => directory.GetApproversForWaitingTask(r.AssigneeId, r.AssigneeDepartmentId, r.AssignedById).Contains(userId))
            .ToList();

        return BaseResult<List<TaskApprovalResult>>.Success(mapper.Map<List<TaskApprovalResult>>(mine));
    }
}