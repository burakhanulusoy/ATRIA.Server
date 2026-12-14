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

// "Yaptım'ı geri al": yanlışlıkla tıklanan görev tekrar Yapılacak olur.
//   Kişisel görev: Yapıldı -> Yapılacak (her zaman)
//   Toplantı görevi: SADECE onay beklerken (14 Aralık 2026 kararı). Onaylanmış görev o tarihte öyle kalır, geri açılmaz.
public class ReopenTaskHandler(
    IRepository<WorkTask> taskRepository,
    UserManager<AppUser> userManager,
    TaskApproverResolver approverResolver,
    WorkTaskHistoryWriter history,
    WorkTaskNotificationService notifications,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<ReopenTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(ReopenTaskCommand request, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id, t => t.Meeting);

        bool notReleasedYet = task is not null && task.Kind == WorkTaskKind.Meeting && task.ReleasedAt is null;
        if (task is null || task.AssigneeId != currentUser.UserId || notReleasedYet)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        if (task.Status == WorkTaskStatus.ToDo)
        {
            return BaseResult<WorkTaskResult>.Conflict("Bu görev zaten yapılacaklar arasında.");
        }

        if (task.Kind == WorkTaskKind.Personal)
        {
            task.Status = WorkTaskStatus.ToDo;
            task.CompletedAt = null;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
        }

        // ---------- Toplantı görevi ----------
        if (task.Status == WorkTaskStatus.Done)
        {
            return BaseResult<WorkTaskResult>.Conflict("Onaylanmış görev geri açılamaz.");
        }

        AppUser? assignee = await userManager.FindByIdAsync(task.AssigneeId.ToString());
        if (assignee is null)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        // Onaylayıcının listesinden düşsün diye kimin listesinde olduğunu değiştirmeden ÖNCE bul
        TaskApproverDirectory directory = await approverResolver.LoadAsync(task.CompanyId, [task.AssignedById], cancellationToken);
        IReadOnlyList<Guid> approverIds = directory.GetApproversForWaitingTask(assignee.Id, assignee.DepartmentId, task.AssignedById);

        task.Status = WorkTaskStatus.ToDo;
        task.CompletedAt = null;
        history.Record(task, WorkTaskAction.CompletionUndone, assignee.Id, assignee.FullName);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.ApprovalsChangedAsync(task, approverIds);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}