using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Departments.Commands;

// "Departmanın adını ve kapasitesini güncelle" isteği.
// Kat burada yok: tasarımda kat değiştirme yok (sadece "Adı değiştir" ve kapasite var).
// Cevap: veri dönmüyor, sadece başarılı/başarısız (BaseResult<object>).
public record UpdateDepartmentCommand : IRequest<BaseResult<object>>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Capacity { get; init; }
}