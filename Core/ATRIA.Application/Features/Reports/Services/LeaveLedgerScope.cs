using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Reports.Services;

// İK ve müdürün izin defteri kapsamı: tek kişi (userId), departman ya da bütün şirket. Yetki, kişi ve yıl kontrolü burada.
public class LeaveLedgerScope(ICurrentUserService currentUser, IReportReadService reportReadService)
{
    public async Task<LeaveLedgerScopeResult> ResolveAsync(
        Guid companyId, Guid? userId, Guid? departmentId, int year, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsInRole(RoleNames.Manager) && !currentUser.IsInRole(RoleNames.HumanResources))
        {
            return LeaveLedgerScopeResult.Deny(ErrorType.Forbidden, "Başkasının izin defterini sadece İK ve müdür alabilir.");
        }

        // Tek kişi
        if (userId is Guid id)
        {
            IReadOnlyList<LedgerPersonRow> found = await reportReadService.GetLedgerPeopleAsync(companyId, [id], null, cancellationToken);
            LedgerPersonRow? person = found.FirstOrDefault();
            if (person is null)
            {
                return LeaveLedgerScopeResult.Deny(ErrorType.NotFound, "Kişi bulunamadı.");
            }

            if (!LedgerYear.HasLedger(person.CreatedAt, year))
            {
                return LeaveLedgerScopeResult.Deny(ErrorType.Validation, "Bu yıl için izin defteri yok: kişi Atria'ya daha sonra eklendi.");
            }

            return LeaveLedgerScopeResult.Allow(found, person.FullName, ReportFileName.PersonPart(person.FirstName, person.LastName));
        }

        // Departman ya da bütün şirket (o yıl Atria'da olanlar)
        string scopeName = "Tüm şirket";
        string? fileNamePart = null;
        if (departmentId is Guid selectedId)
        {
            ReportDepartmentRow? department = (await reportReadService.GetReportDepartmentsAsync(companyId, cancellationToken))
                .FirstOrDefault(d => d.Id == selectedId);
            if (department is null)
            {
                return LeaveLedgerScopeResult.Deny(ErrorType.NotFound, "Departman bulunamadı.");
            }

            scopeName = department.Name;
            fileNamePart = ReportFileName.PersonPart(department.Name, string.Empty);
        }

        List<LedgerPersonRow> people = (await reportReadService.GetLedgerPeopleAsync(companyId, null, departmentId, cancellationToken))
            .Where(p => LedgerYear.HasLedger(p.CreatedAt, year))
            .ToList();

        return LeaveLedgerScopeResult.Allow(people, scopeName, fileNamePart);
    }
}

public class LeaveLedgerScopeResult
{
    public IReadOnlyList<LedgerPersonRow> People { get; private init; } = [];
    public string ScopeName { get; private init; } = string.Empty;
    public string? FileNamePart { get; private init; }
    public bool IsAllowed { get; private init; }
    public ErrorType ErrorType { get; private init; } = ErrorType.None;
    public string? ErrorMessage { get; private init; }

    public static LeaveLedgerScopeResult Allow(IReadOnlyList<LedgerPersonRow> people, string scopeName, string? fileNamePart)
    {
        return new LeaveLedgerScopeResult { People = people, ScopeName = scopeName, FileNamePart = fileNamePart, IsAllowed = true };
    }

    public static LeaveLedgerScopeResult Deny(ErrorType type, string message)
    {
        return new LeaveLedgerScopeResult { ErrorType = type, ErrorMessage = message };
    }

    public BaseResult<T> ToFailure<T>()
    {
        return ErrorType == ErrorType.Validation
            ? BaseResult<T>.Fail("Year", ErrorMessage!, ErrorType.Validation)
            : BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }
}