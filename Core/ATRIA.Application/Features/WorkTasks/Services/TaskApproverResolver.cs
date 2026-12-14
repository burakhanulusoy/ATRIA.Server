using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.WorkTasks.Services;

// TaskApproverDirectory'yi veritabanından doldurur (LeaveApproverResolver ile aynı mantık).
// Kullananlar: "Yaptım" (onay gerekiyor mu?), onay/iade (yetki), onay bekleyenler listesi, ekibin görevleri (kapsam), bildirimler.
public class TaskApproverResolver(
    IRepository<Department> departmentRepository,
    IUserReadService userReadService)
{
    // assignerIds: görevi verenler (3. kural için hesapları aktif mi?). Ekibin görevleri gibi gerekmeyen yerde boş verilir.
    public async Task<TaskApproverDirectory> LoadAsync(Guid companyId, IEnumerable<Guid?> assignerIds, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<UserContactRow> managers = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager, cancellationToken);

        // Departmanlar yöneticileriyle (şirket filtresi otomatik). Hesabı aktif olmayan yönetici sayılmaz.
        List<Department> departments = await departmentRepository.GetAllAsync(d => d.Manager);
        var departmentManagerIds = new Dictionary<Guid, Guid>();
        foreach (Department department in departments)
        {
            if (department.Manager is not null && department.Manager.Status == AccountStatus.Active)
            {
                departmentManagerIds[department.Id] = department.Manager.Id;
            }
        }

        // Görevi verenlerden hesabı aktif olanlar (tek sorgu)
        List<Guid> ids = assignerIds.Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var activeAssignerIds = new HashSet<Guid>();
        if (ids.Count > 0)
        {
            IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(companyId, ids, cancellationToken);
            activeAssignerIds = cards.Where(c => c.Status == AccountStatus.Active).Select(c => c.Id).ToHashSet();
        }

        return new TaskApproverDirectory(managers.Select(m => m.Id).ToHashSet(), departmentManagerIds, activeAssignerIds);
    }
}