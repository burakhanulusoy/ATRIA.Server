using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// Şimdilik sadece görevin sahibi görür. Toplantılar modülünde departman yöneticisi de
// ekibinin toplantı görevlerini görebilecek (kişisel görevleri asla).
public class GetTaskHandler(
    IRepository<WorkTask> taskRepository,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetTaskQuery, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(GetTaskQuery request, CancellationToken cancellationToken)
    {
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id, t => t.Meeting);   // Toplantı adıyla

        // Toplantı sürerken verilen görev henüz kişiye düşmedi: Görevlerim'de yok (toplantının görev listesinde)
        bool notReleasedYet = task is not null && task.Kind == WorkTaskKind.Meeting && task.ReleasedAt is null;
        if (task is null || task.AssigneeId != currentUser.UserId || notReleasedYet)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}