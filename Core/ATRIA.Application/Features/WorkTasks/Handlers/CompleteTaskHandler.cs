using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// "Yaptım"
//   Kişisel görev: doğrudan Yapıldı (onay yok)
//   Toplantı görevi: kurala göre (TaskApproverDirectory) onaylayıcı varsa "Onay bekliyor", yoksa doğrudan "Yapıldı".
// CompletedAt = "Yaptım" anı: gecikme buna göre hesaplanır, onayın ne zaman geldiğine göre değil.
public class CompleteTaskHandler(
    IRepository<WorkTask> taskRepository,
    UserManager<AppUser> userManager,
    TaskApproverResolver approverResolver,
    WorkTaskHistoryWriter history,
    WorkTaskNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CompleteTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        // Toplantı adıyla (cevaptaki görev kartı için)
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id, t => t.Meeting);

        // Toplantı sürerken verilen görev henüz kişiye düşmedi: Görevlerim'de yok
        bool notReleasedYet = task is not null && task.Kind == WorkTaskKind.Meeting && task.ReleasedAt is null;
        if (task is null || task.AssigneeId != currentUser.UserId || notReleasedYet)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        // Çift tıklama ya da eski sekme: görev zaten Yapılacak değil
        if (task.Status == WorkTaskStatus.Done)
        {
            return BaseResult<WorkTaskResult>.Conflict("Bu görev zaten yapıldı.");
        }

        if (task.Status == WorkTaskStatus.AwaitingApproval)
        {
            return BaseResult<WorkTaskResult>.Conflict("Bu görev zaten onay bekliyor.");
        }

        task.CompletedAt = DateTime.UtcNow;

        if (task.Kind == WorkTaskKind.Personal)
        {
            task.Status = WorkTaskStatus.Done;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
        }

        // ---------- Toplantı görevi: onay gerekiyor mu? ----------
        AppUser? assignee = await userManager.FindByIdAsync(task.AssigneeId.ToString());
        if (assignee is null)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        TaskApproverDirectory directory = await approverResolver.LoadAsync(task.CompanyId, [task.AssignedById], cancellationToken);
        IReadOnlyList<Guid> approverIds = directory.GetApprovers(assignee.Id, assignee.DepartmentId, task.AssignedById);

        bool needsApproval = approverIds.Count > 0;
        task.Status = needsApproval ? WorkTaskStatus.AwaitingApproval : WorkTaskStatus.Done;
        history.Record(task, WorkTaskAction.Completed, assignee.Id, assignee.FullName, needsApproval ? null : "Onay gerekmiyor");

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.ApprovalsChangedAsync(task, approverIds);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}