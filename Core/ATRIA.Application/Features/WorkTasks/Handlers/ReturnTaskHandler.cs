using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// İade ("Onaylamıyorum"): not zorunlu (validator). Görev tekrar "Yapılacak" olur, "Yaptım" anı silinir;
// not görev kartında (ReviewNote) durur ve kişiye bildirim gider. Kişi düzeltip tekrar "Yaptım" der.
public class ReturnTaskHandler(
    TaskReviewAccess reviewAccess,
    WorkTaskHistoryWriter history,
    WorkTaskNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<ReturnTaskCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ReturnTaskCommand request, CancellationToken cancellationToken)
    {
        TaskReview review = await reviewAccess.LoadAsync(request.Id, cancellationToken);
        if (!review.IsAllowed)
        {
            return review.ToFailure<bool>();
        }

        string note = request.Note.Trim();
        review.Task.Status = WorkTaskStatus.ToDo;
        review.Task.CompletedAt = null;
        review.Task.ReviewNote = note;
        history.Record(review.Task, WorkTaskAction.Returned, review.Reviewer.Id, review.Reviewer.FullName, note);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.ReviewedAsync(review.Task, false, note, review.Reviewer.FullName);
        await notifications.ApprovalsChangedAsync(review.Task, review.ApproverIds);

        return BaseResult<bool>.Success(true);
    }
}