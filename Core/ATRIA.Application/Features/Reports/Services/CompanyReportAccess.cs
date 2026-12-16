using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Reports.Services;

// Şirket raporunda kim neyi görür (16 Aralık 2026). Ekran, PDF ve Excel aynı kuralı kullanır.
// - Müdür: bütün şirket; departman süzgeci serbest.
// - Departman yöneticisi: sadece yönettiği departman (süzgeç kilitli; başka departman isterse 403).
// - İK ve çalışan: 403.
public class CompanyReportAccess(ICurrentUserService currentUser, IReportReadService reportReadService)
{
    public async Task<CompanyReportAccessResult> ResolveAsync(Guid companyId, Guid? departmentId, CancellationToken cancellationToken = default)
    {
        bool isCompanyManager = currentUser.IsInRole(RoleNames.Manager);
        if (!isCompanyManager && !currentUser.IsInRole(RoleNames.DepartmentManager))
        {
            return CompanyReportAccessResult.Deny(ErrorType.Forbidden, "Şirket raporunu sadece müdür ve departman yöneticileri görebilir.");
        }

        // Görebildiği departmanlar: müdür hepsi, departman yöneticisi yönettikleri
        IReadOnlyList<ReportDepartmentRow> departments = await reportReadService.GetReportDepartmentsAsync(companyId, cancellationToken);
        List<ReportDepartmentRow> allowed = isCompanyManager
            ? departments.ToList()
            : departments.Where(d => d.ManagerId == currentUser.UserId).ToList();

        if (!isCompanyManager && allowed.Count == 0)
        {
            return CompanyReportAccessResult.Deny(ErrorType.Forbidden, "Yönettiğiniz bir departman yok.");
        }

        if (departmentId is Guid selectedId)
        {
            if (allowed.All(d => d.Id != selectedId))
            {
                return isCompanyManager
                    ? CompanyReportAccessResult.Deny(ErrorType.NotFound, "Departman bulunamadı.")
                    : CompanyReportAccessResult.Deny(ErrorType.Forbidden, "Sadece yönettiğiniz departmanın raporunu görebilirsiniz.");
            }

            return CompanyReportAccessResult.Allow(new CompanyReportScope([selectedId], selectedId, allowed, isCompanyManager));
        }

        if (isCompanyManager)
        {
            return CompanyReportAccessResult.Allow(new CompanyReportScope(null, null, allowed, true));
        }

        // Departman yöneticisi: yönettiği departman(lar)a kilitli
        Guid? only = allowed.Count == 1 ? allowed[0].Id : null;
        return CompanyReportAccessResult.Allow(new CompanyReportScope(allowed.Select(d => d.Id).ToList(), only, allowed, false));
    }
}

public class CompanyReportAccessResult
{
    public CompanyReportScope? Scope { get; private init; }
    public ErrorType ErrorType { get; private init; } = ErrorType.None;
    public string? ErrorMessage { get; private init; }

    public bool IsAllowed => Scope is not null;

    public static CompanyReportAccessResult Allow(CompanyReportScope scope)
    {
        return new CompanyReportAccessResult { Scope = scope };
    }

    public static CompanyReportAccessResult Deny(ErrorType type, string message)
    {
        return new CompanyReportAccessResult { ErrorType = type, ErrorMessage = message };
    }

    // Reddi handler'ın kendi sonuç türüne çevirir (404 ya da 403)
    public BaseResult<T> ToFailure<T>()
    {
        return BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }
}