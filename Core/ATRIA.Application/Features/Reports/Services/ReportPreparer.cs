using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Reports.Services;

// PDF ve Excel'deki "Hazırlayan: Selim Ertürk (Müdür)" yazısı: dosyayı indiren kişi ve en geniş yetkili rolü.
// Kağıda dökülen kişisel veride kimin çıkardığı görünsün (16 Aralık 2026, 4b ve 4c).
public class ReportPreparer(ICurrentUserService currentUser, IReportReadService reportReadService)
{
    public async Task<string> GetPreparedByAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        string role = new[] { RoleNames.Manager, RoleNames.HumanResources, RoleNames.DepartmentManager }
            .FirstOrDefault(currentUser.IsInRole) ?? RoleNames.Employee;
        string roleName = DisplayNames.ForRole(role);

        ReportPersonRow? person = await reportReadService.GetReportPersonAsync(companyId, currentUser.UserId!.Value, cancellationToken);
        return person is null ? roleName : $"{person.FirstName} {person.LastName} ({roleName})";
    }
}