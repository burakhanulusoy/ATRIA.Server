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

public class CreatePersonalTaskHandler(
    IRepository<WorkTask> taskRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CreatePersonalTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(CreatePersonalTaskCommand request, CancellationToken cancellationToken)
    {
        // Kişisel görev her zaman giriş yapanın kendisine eklenir (başkasına kişisel görev eklenemez)
        var task = new WorkTask
        {
            CompanyId = currentUser.CompanyId!.Value,
            AssigneeId = currentUser.UserId!.Value,
            Kind = WorkTaskKind.Personal,
            Title = request.Title.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            DueDate = request.DueDate,
            Status = WorkTaskStatus.ToDo
        };

        taskRepository.Add(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}