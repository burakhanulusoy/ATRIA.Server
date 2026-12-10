using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Departments.Commands;

// "Yeni departman (yeni kat) ekle" isteği. Angular formdan bu üç alanı gönderir.
// Cevap: yeni departmanın Id'si (Angular yeni kartı seçili hale getirebilsin diye).
// init: değer sadece oluşturulurken (JSON'dan okunurken) atanır, sonra değiştirilemez.
//
// Yönetici bu istekte yok: "Yönetici değiştir" ayrı bir işlem olacak (tasarımda da öyle: detayda "Değiştir" düğmesi).
// CompanyId de yok: şirketi Angular'dan değil, token'dan alacağız (handler'da açıklıyorum).
public record CreateDepartmentCommand : IRequest<BaseResult<Guid>>
{
    public string Name { get; init; } = string.Empty;
    public int Floor { get; init; }
    public int Capacity { get; init; }
}