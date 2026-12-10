using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Queries;
using ATRIA.Application.Features.Departments.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

// GetDepartmentsQuery geldiğinde MediatR bu sınıfı çalıştırır.
// IRequestHandler<İstek, Cevap>: "ben GetDepartmentsQuery'yi karşılarım, BaseResult<List<DepartmentResult>> dönerim."
public class GetDepartmentsQueryHandler(IRepository<Department> repository, IMapper mapper)
    : IRequestHandler<GetDepartmentsQuery, BaseResult<List<DepartmentResult>>>
{
    public async Task<BaseResult<List<DepartmentResult>>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken)
    {
        // Departmanları yöneticisi ve kişileriyle birlikte getir (eager loading).
        // Şirket ve soft delete filtreleri OTOMATİK: sadece giriş yapanın şirketinin, silinmemiş departmanları gelir.
        //
        // İkinci include "filtreli include": kişilerin HEPSİNİ değil, sadece hesabı Aktif ya da
        // İlk giriş bekleniyor olanları getirir. Taslaklar (henüz hesabı yok) ve Kapalı hesaplar (ayrılanlar)
        // departmanda sayılmaz; böylece ekrandaki "5 / 8 kişi" doğru çıkar.
        var departments = await repository.GetAllAsync(
            d => d.Manager,
            d => d.Users.Where(u => u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin));

        // Tasarımda en üst kat en üstte: Kat 3, Kat 2, Kat 1.
        // Bir şirkette birkaç departman olduğu için sıralamayı bellekte yapmak sorun değil.
        var orderedDepartments = departments.OrderByDescending(d => d.Floor).ToList();

        // Entity listesini Result listesine çevir (DepartmentProfile'daki kurallarla).
        var results = mapper.Map<List<DepartmentResult>>(orderedDepartments);

        return BaseResult<List<DepartmentResult>>.Success(results);
    }
}