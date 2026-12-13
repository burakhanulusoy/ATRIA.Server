using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Domain.Entities;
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
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id);
        if (task is null || task.AssigneeId != currentUser.UserId)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}