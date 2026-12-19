using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Status null ise: taslaklar HARİÇ herkes (Tümü). Secured true ise sadece hesabı güvenliğe alınmış kişiler
// (Hesap süzgecindeki "Güvenliğe alındı", Profilim P8; durumla birlikte de kullanılabilir).
public record PeopleListFilter(
    string? Search,
    Guid? DepartmentId,
    string? Role,
    AccountStatus? Status,
    bool? Secured = null);