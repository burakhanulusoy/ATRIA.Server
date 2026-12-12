using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Office.Commands;

// "Düzeni kaydet": katın BÜTÜN düzeni tek seferde (tasarımda değişiklikler birikip tek düğmeyle kaydediliyor).
// Listede olmayan mevcut gruplar silinir; Id'si olmayan gruplar yeni oluşturulur.
public record SaveFloorLayoutCommand(
    Guid DepartmentId,
    IReadOnlyList<DeskGroupInput> Groups) : IRequest<BaseResult<bool>>;

// Bir grup. Id: mevcut grupsa dolu, yeni grupsa null.
// Desks: her masada oturan kişinin Id'si; boş masa null. Uzunluğu DeskCount'a eşit olmalı.
public record DeskGroupInput(
    Guid? Id,
    string Name,
    int DeskCount,
    IReadOnlyList<Guid?> Desks);