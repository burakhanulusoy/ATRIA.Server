using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Departments.Commands;

// "Departmanı sil" isteği. Sadece Id yeterli.
// Gerçekten silinmez: interceptor soft delete'e çevirir (IsDeleted = true).
public record DeleteDepartmentCommand : IRequest<BaseResult<object>>
{
    public Guid Id { get; init; }
}