using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Services;

// "Bu talep şu an KİMİN onayını bekliyor?" sorusunun TEK cevabı.
// İki yer aynı kuralı kullanır, bu yüzden kural bir kez burada yazılır:
//   1) DecideLeaveRequestHandler: onaylamak isteyen kişi bu listede mi? (yetki)
//   2) LeaveNotificationService: e-posta ve canlı sinyal kime gidecek? (bildirim)
// Kural değişirse (örneğin "İK yoksa müdür") ikisi birlikte değişir; yetki ile bildirim asla ayrışmaz.
public class LeaveApproverResolver(
    UserManager<AppUser> userManager,
    IRepository<Department> departmentRepository,
    IUserReadService userReadService)
{
    // Talebin şu anki adımında karar verebilecek kişiler. Talep onay beklemiyorsa boş liste.
    public async Task<IReadOnlyList<UserContactRow>> GetCurrentApproversAsync(LeaveRequest leave, AppUser owner)
    {
        if (leave.Status == LeaveStatus.PendingManager)
        {
            UserContactRow? manager = await GetDepartmentManagerAsync(owner);

            if (manager is null)
            {
                return [];
            }

            return [manager];
        }

        if (leave.Status == LeaveStatus.PendingHumanResources)
        {
            return await GetHumanResourcesApproversAsync(leave.CompanyId, owner.Id);
        }

        return [];
    }

    // Talep sahibinin departman yöneticisi. Yoksa, kişinin kendisiyse ya da hesabı aktif değilse null.
    // Bildirimlerde de kullanılır (İK onaylayınca yöneticiye "ekibinizden biri izinli" e-postası).
    public async Task<UserContactRow?> GetDepartmentManagerAsync(AppUser owner)
    {
        if (owner.DepartmentId is null)
        {
            return null;
        }

        Department? department = await departmentRepository.GetByIdAsync(owner.DepartmentId.Value);

        // Yönetici kendi talebini onaylayamaz (onun talebi zaten doğrudan İK'ya gider)
        if (department is null || department.ManagerId is null || department.ManagerId == owner.Id)
        {
            return null;
        }

        AppUser? manager = await userManager.FindByIdAsync(department.ManagerId.Value.ToString());

        if (manager is null || manager.Status != AccountStatus.Active)
        {
            return null;
        }

        return new UserContactRow(manager.Id, manager.FullName, manager.Email ?? string.Empty);
    }

    // İK adımının onaylayıcıları: talep sahibi DIŞINDAKİ aktif İK çalışanları.
    // Hiç yoksa (örneğin talep sahibi şirketin tek İK'sı) şirketin müdürü onaylar.
    private async Task<IReadOnlyList<UserContactRow>> GetHumanResourcesApproversAsync(Guid companyId, Guid ownerId)
    {
        IReadOnlyList<UserContactRow> humanResources = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.HumanResources);
        List<UserContactRow> approvers = humanResources.Where(u => u.Id != ownerId).ToList();

        if (approvers.Count > 0)
        {
            return approvers;
        }

        IReadOnlyList<UserContactRow> managers = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager);
        return managers.Where(u => u.Id != ownerId).ToList();
    }
}