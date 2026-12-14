using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.WorkTasks.Services;

// Onay ve iadenin ortak kontrolü: görev var mı, onay bekliyor mu, bakan kişi ŞU AN onaylayıcısı mı?
// Onaylayıcı o an hesaplanır (TaskApproverDirectory): yönetici değiştiyse eski yönetici artık onaylayamaz.
public class TaskReviewAccess(
    IRepository<WorkTask> taskRepository,
    UserManager<AppUser> userManager,
    TaskApproverResolver approverResolver,
    ICurrentUserService currentUser)
{
    public async Task<TaskReview> LoadAsync(Guid taskId, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(taskId);
        if (task is null || task.Kind != WorkTaskKind.Meeting || task.ReleasedAt is null)
        {
            return TaskReview.Deny("Görev bulunamadı.", ErrorType.NotFound);
        }

        if (task.Status != WorkTaskStatus.AwaitingApproval)
        {
            return TaskReview.Deny("Bu görev onay beklemiyor.", ErrorType.Conflict);
        }

        AppUser? assignee = await userManager.FindByIdAsync(task.AssigneeId.ToString());
        AppUser? reviewer = currentUser.UserId is Guid userId ? await userManager.FindByIdAsync(userId.ToString()) : null;
        if (assignee is null || reviewer is null)
        {
            return TaskReview.Deny("Görev bulunamadı.", ErrorType.NotFound);
        }

        TaskApproverDirectory directory = await approverResolver.LoadAsync(task.CompanyId, [task.AssignedById], cancellationToken);
        IReadOnlyList<Guid> approverIds = directory.GetApproversForWaitingTask(assignee.Id, assignee.DepartmentId, task.AssignedById);

        if (!approverIds.Contains(reviewer.Id))
        {
            return TaskReview.Deny("Bu görevi onaylama yetkiniz yok.", ErrorType.Forbidden);
        }

        return TaskReview.Allow(task, reviewer, approverIds);
    }
}

// Kontrolün sonucu. İzin varsa Task, Reviewer ve ApproverIds dolu.
public class TaskReview
{
    public WorkTask Task { get; private init; } = null!;
    public AppUser Reviewer { get; private init; } = null!;
    public IReadOnlyList<Guid> ApproverIds { get; private init; } = [];   // Bu görevin bütün onaylayıcıları (listeleri güncellensin)

    public string? ErrorMessage { get; private init; }
    public ErrorType ErrorType { get; private init; }

    public bool IsAllowed
    {
        get { return ErrorMessage is null; }
    }

    public BaseResult<T> ToFailure<T>()
    {
        return BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }

    public static TaskReview Allow(WorkTask task, AppUser reviewer, IReadOnlyList<Guid> approverIds)
    {
        return new TaskReview { Task = task, Reviewer = reviewer, ApproverIds = approverIds };
    }

    public static TaskReview Deny(string message, ErrorType type)
    {
        return new TaskReview { ErrorMessage = message, ErrorType = type };
    }
}