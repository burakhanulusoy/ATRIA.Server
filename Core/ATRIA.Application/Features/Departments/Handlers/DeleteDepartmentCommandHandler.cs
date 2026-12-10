using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

public class DeleteDepartmentCommandHandler(
    IRepository<Department> repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteDepartmentCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
    {
        // 1) Departmanı, KAPALI OLMAYAN bütün kişileriyle getir.
        //    Kapasitede sadece aktifleri saydık; silmede taslakları da sayıyoruz: henüz hesabı açılmamış ama
        //    bu departmana yazılmış biri varken departman silinirse o taslak sahipsiz kalır.
        //    Kapalı hesaplar (ayrılanlar) engel değil; geçmiş kayıtları için departman bağlantıları kalabilir.
        var department = await repository.GetByIdAsync(
            request.Id,
            d => d.Users.Where(u => u.Status != AccountStatus.Closed));

        if (department == null)
        {
            return BaseResult<object>.NotFound("Departman bulunamadı.");
        }

        // 2) KURAL: Departman sadece içinde kimse yokken silinebilir.
        if (department.Users.Count > 0)
        {
            return BaseResult<object>.Fail(
                $"Departman sadece içinde kimse yokken silinebilir. Şu an {department.Users.Count} kişi var; önce departmanlarını değiştirin.");
        }

        // 3) Sil. Interceptor bunu soft delete'e çevirir: IsDeleted = true, DeletedAt = şimdi.
        //    Departman kanalının mesajlarının arşive alınması mesajlaşma modülünde buraya eklenecek.
        repository.Delete(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<object>.Success();
    }
}