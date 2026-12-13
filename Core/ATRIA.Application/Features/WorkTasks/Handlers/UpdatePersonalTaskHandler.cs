using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

public class UpdatePersonalTaskHandler(
    IRepository<WorkTask> taskRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<UpdatePersonalTaskCommand, BaseResult<WorkTaskResult>>
{
    public async Task<BaseResult<WorkTaskResult>> Handle(UpdatePersonalTaskCommand request, CancellationToken cancellationToken)
    {
        // Başkasının görevi yokmuş gibi: varlığı sızmasın (kişisel görevi sadece sahibi görür)
        WorkTask? task = await taskRepository.GetByIdAsync(request.Id);
        if (task is null || task.AssigneeId != currentUser.UserId)
        {
            return BaseResult<WorkTaskResult>.NotFound("Görev bulunamadı.");
        }

        // Toplantı görevi toplantıda verilir ve sonradan değiştirilemez (proje kuralı)
        if (task.Kind != WorkTaskKind.Personal)
        {
            return BaseResult<WorkTaskResult>.Conflict("Toplantı görevleri değiştirilemez.");
        }

        // Tarih değişiyorsa yeni tarih bugün ya da sonrası olmalı. Değişmiyorsa eski (geçmiş) tarih kalabilir:
        // gecikmiş bir görevin sadece başlığı düzeltilebilsin.
        if (request.DueDate != task.DueDate && request.DueDate < AppTimeZone.TodayInTurkey())
        {
            return BaseResult<WorkTaskResult>.Fail("DueDate", "Bitiş tarihi bugün ya da sonrası olmalı.", ErrorType.Validation);
        }

        task.Title = request.Title.Trim();
        task.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        task.DueDate = request.DueDate;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<WorkTaskResult>.Success(mapper.Map<WorkTaskResult>(task));
    }
}