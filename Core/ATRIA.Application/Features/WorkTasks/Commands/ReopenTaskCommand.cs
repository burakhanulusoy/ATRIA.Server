using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

// "Yaptım'ı geri al": görev tekrar Yapılacak olur
public record ReopenTaskCommand(Guid Id) : IRequest<BaseResult<WorkTaskResult>>;