using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// "Yaptım'ı geri al": yanlışlıkla tıklanan görev tekrar Yapılacak olur.
// Toplantı görevinde geri alma kuralı (muhtemelen sadece yönetici onayından önce) Toplantılar modülünde konuşulacak.
public class ReopenTaskHandler(
    IRepository<WorkTask> taskRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<ReopenTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(ReopenTaskCommand request, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id);
        if (task is null || task.AssigneeId != currentUser.UserId)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        if (task.Kind != WorkTaskKind.Personal)
        {
            return BaseResult<WorkTaskResult>.Conflict("Toplantı görevlerinde geri alma henüz yok.");
        }

        if (task.Status != WorkTaskStatus.Done)
        {
            return BaseResult<WorkTaskResult>.Conflict("Bu görev zaten yapılacaklar arasında.");
        }

        task.Status = WorkTaskStatus.ToDo;
        task.CompletedAt = null;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}