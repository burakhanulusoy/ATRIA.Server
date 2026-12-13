using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

public class DeletePersonalTaskHandler(
    IRepository<WorkTask> taskRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<DeletePersonalTaskCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeletePersonalTaskCommand request, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id);
        if (task is null || task.AssigneeId != currentUser.UserId)
        {
            return BaseResult<bool>.NotFound("Görev bulunamadı.");
        }

        // Toplantı görevi silinemez: toplantı kaydının ve tutanağın parçası
        if (task.Kind != WorkTaskKind.Personal)
        {
            return BaseResult<bool>.Conflict("Toplantı görevleri silinemez.");
        }

        // Soft delete (interceptor IsDeleted = true yapar)
        taskRepository.Delete(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}