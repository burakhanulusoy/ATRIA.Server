using ATRIA.Application.Base;
using ATRIA.Application.Features.WorkTasks.Results;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

// Kişisel görev ekleme. Görev her zaman giriş yapan kişiye eklenir (kimde olduğu istekten değil token'dan).
public record CreatePersonalTaskCommand(string Title, string? Note, DateOnly DueDate) : IRequest<BaseResult<WorkTaskResult>>;