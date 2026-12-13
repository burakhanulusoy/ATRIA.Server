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

//  "Yaptım"
//   Kişisel görev: doğrudan Yapıldı (onay yok)
//   Toplantı görevi: Toplantılar modülünde eklenecek (kim onaylar kuralına göre Onay bekliyor ya da Yapıldı)
public class CompleteTaskHandler(
    IRepository<WorkTask> taskRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CompleteTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id);
        if (task is null || task.AssigneeId != currentUser.UserId)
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

        if (task.Kind != WorkTaskKind.Personal)
        {
            return BaseResult<WorkTaskResult>.Conflict("Toplantı görevleri henüz tamamlanamıyor.");
        }

        task.Status = WorkTaskStatus.Done;
        task.CompletedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}