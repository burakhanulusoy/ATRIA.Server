using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Departments.Commands;

// "Bu departmanın yöneticisini şu kişi yap." Tasarımdaki "Değiştir" düğmesi.
// Seçilecek kişilerin listesi zaten GetDepartments cevabında var (Members), ayrı bir istek gerekmiyor.
public record ChangeDepartmentManagerCommand : IRequest<BaseResult<object>>
{
    public Guid DepartmentId { get; init; }
    public Guid ManagerId { get; init; }
}