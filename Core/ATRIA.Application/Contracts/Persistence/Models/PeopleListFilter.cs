using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Kişiler filtresi: liste ekranı ve Excel'e aktarma AYNI filtreyi kullanır.
// Status null ise: taslaklar HARİÇ herkes (Tümü).
public record PeopleListFilter(
    string? Search,
    Guid? DepartmentId,
    string? Role,
    AccountStatus? Status);