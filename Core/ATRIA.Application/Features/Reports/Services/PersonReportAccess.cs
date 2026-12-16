using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Yöneticinin kişi raporunda "kim kimi görür" kuralı (16 Aralık 2026, 4b). Rapor, PDF ve kişi arama aynı kuralı kullanır.
// - Kendi raporu: herkes açabilir, izin türleri gizlenmez (Raporum ile aynı içerik).
// - Müdür: şirketteki herkes; kapatılmış hesaplar da.
// - Departman yöneticisi: bugün yönettiği departmandaki açık hesaplar (aktif ve ilk girişi bekleyen).
// - İK ve çalışan: başkasının raporunu göremez (403).
// - Taslak hesap ve başka şirketin kişisi: 404.
public class PersonReportAccess(ICurrentUserService currentUser, IReportReadService reportReadService)
{
    public const string NotAllowedMessage = "Kişi raporlarını sadece müdür ve departman yöneticileri görebilir.";
    public const string NotInTeamMessage = "Sadece kendi ekibinizdeki kişilerin raporunu görebilirsiniz.";

    // Rapor istenen kişiyi bulur ve yetkiyi kontrol eder
    public async Task<PersonReportAccessResult> ResolveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        ReportPersonRow? person = await reportReadService.GetReportPersonAsync(companyId, userId, cancellationToken);
        if (person is null || person.Status == AccountStatus.Draft)
        {
            return PersonReportAccessResult.Deny(ErrorType.NotFound, "Kişi bulunamadı.");
        }

        if (userId == currentUser.UserId)
        {
            return PersonReportAccessResult.Allow(person, isSelf: true);
        }

        PersonReportScope? scope = await GetScopeAsync(companyId, cancellationToken);
        if (scope is null)
        {
            return PersonReportAccessResult.Deny(ErrorType.Forbidden, NotAllowedMessage);
        }

        bool statusAllowed = person.Status is AccountStatus.Active or AccountStatus.PendingFirstLogin
                             || (scope.IncludeClosed && person.Status == AccountStatus.Closed);
        bool departmentAllowed = scope.DepartmentIds is null
                                 || (person.DepartmentId is Guid departmentId && scope.DepartmentIds.Contains(departmentId));

        return statusAllowed && departmentAllowed
            ? PersonReportAccessResult.Allow(person, isSelf: false)
            : PersonReportAccessResult.Deny(ErrorType.Forbidden, NotInTeamMessage);
    }

    // Raporunu açabileceği kişilerin kapsamı. Müdür ve departman yöneticisi değilse null.
    public async Task<PersonReportScope?> GetScopeAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole(RoleNames.Manager))
        {
            return new PersonReportScope(null, IncludeClosed: true);
        }

        if (!currentUser.IsInRole(RoleNames.DepartmentManager))
        {
            return null;
        }

        IReadOnlyList<ReportDepartmentRow> departments = await reportReadService.GetReportDepartmentsAsync(companyId, cancellationToken);
        List<Guid> managed = departments.Where(d => d.ManagerId == currentUser.UserId).Select(d => d.Id).ToList();
        return new PersonReportScope(managed, IncludeClosed: false);
    }

    // PDF'teki "Hazırlayan" satırı için rolün ekrandaki adı (en geniş yetkili rol)
    public string GetCurrentRoleName()
    {
        string role = new[] { RoleNames.Manager, RoleNames.HumanResources, RoleNames.DepartmentManager }
            .FirstOrDefault(currentUser.IsInRole) ?? RoleNames.Employee;

        return DisplayNames.ForRole(role);
    }
}

// DepartmentIds boşsa (null) şirketteki herkes
public record PersonReportScope(IReadOnlyCollection<Guid>? DepartmentIds, bool IncludeClosed);

public class PersonReportAccessResult
{
    public ReportPersonRow? Person { get; private init; }
    public bool IsSelf { get; private init; }
    public ErrorType ErrorType { get; private init; } = ErrorType.None;
    public string? ErrorMessage { get; private init; }

    public bool IsAllowed => Person is not null;

    public static PersonReportAccessResult Allow(ReportPersonRow person, bool isSelf)
    {
        return new PersonReportAccessResult { Person = person, IsSelf = isSelf };
    }

    public static PersonReportAccessResult Deny(ErrorType type, string message)
    {
        return new PersonReportAccessResult { ErrorType = type, ErrorMessage = message };
    }

    // Reddi handler'ın kendi sonuç türüne çevirir (404 ya da 403)
    public BaseResult<T> ToFailure<T>()
    {
        return BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }
}