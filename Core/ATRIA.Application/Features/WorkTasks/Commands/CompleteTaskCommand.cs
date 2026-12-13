using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

// "Yaptım". Kişisel görev doğrudan Yapıldı olur; toplantı görevi Toplantılar modülünde onaya gidecek.
public record CompleteTaskCommand(Guid Id) : IRequest<BaseResult<WorkTaskResult>>;