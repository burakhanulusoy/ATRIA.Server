using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Services;

// Kişi hedefli kayıtların "Hedef" sütunundaki ikinci satır: taslaksa "Taslak", değilse departmanı ("Yazılım").
// Müdürün departmanı yok: boş kalır.
public class AuditPersonDescriber(IRepository<Department> departmentRepository)
{
    private const string Draft = "Taslak";

    public async Task<string?> DescribeAsync(AppUser user)
    {
        if (user.Status == AccountStatus.Draft)
        {
            return Draft;
        }

        if (user.DepartmentId is null)
        {
            return null;
        }

        Department? department = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);
        return department?.Name;
    }
}