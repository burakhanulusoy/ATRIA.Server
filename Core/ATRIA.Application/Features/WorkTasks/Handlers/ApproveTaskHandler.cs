using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// Onay: görev "Yapıldı" olur ve o tarihte öyle kalır (geri açılmaz). CompletedAt değişmez: gecikme "Yaptım" anına göre.
public class ApproveTaskHandler(
    TaskReviewAccess reviewAccess,
    WorkTaskHistoryWriter history,
    WorkTaskNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<ApproveTaskCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ApproveTaskCommand request, CancellationToken cancellationToken)
    {
        TaskReview review = await reviewAccess.LoadAsync(request.Id, cancellationToken);
        if (!review.IsAllowed)
        {
            return review.ToFailure<bool>();
        }

        review.Task.Status = WorkTaskStatus.Done;
        review.Task.ReviewNote = null;
        history.Record(review.Task, WorkTaskAction.Approved, review.Reviewer.Id, review.Reviewer.FullName);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.ReviewedAsync(review.Task, true, null, review.Reviewer.FullName);
        await notifications.ApprovalsChangedAsync(review.Task, review.ApproverIds);   // Birden çok onaylayıcı varsa (müdürler) hepsinin listesi

        return BaseResult<bool>.Success(true);
    }
}