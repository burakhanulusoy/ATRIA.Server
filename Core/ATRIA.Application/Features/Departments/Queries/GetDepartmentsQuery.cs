using ATRIA.Application.Base;
using ATRIA.Application.Features.Departments.Results;
using MediatR;

namespace ATRIA.Application.Features.Departments.Queries;

// "Şirketimin departmanlarını getir" isteği.
// Parametresi yok: hangi şirket olduğunu token'dan biliyoruz (şirket filtresi otomatik çalışıyor).
//
// IRequest<...>: MediatR'a "bu isteğin cevabı BaseResult<List<DepartmentResult>> tipinde" der.
// record: sadece veri taşıyan, oluşturulduktan sonra değişmeyen küçük sınıf. İstekler için ideal.
public record GetDepartmentsQuery : IRequest<BaseResult<List<DepartmentResult>>>;