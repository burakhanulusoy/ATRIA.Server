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
        return await GetApproversAsync(leave, owner, leave.Status);
    }

    // (YENİ) Verilen adımın onaylayıcıları. Ayrı metot, çünkü iptalden sonra talebin durumu "Cancelled" olur;
    // bildirim "talep iptalden önce kimin onayındaydı?" sorusunu bu metotla sorar.
    public async Task<IReadOnlyList<UserContactRow>> GetApproversAsync(LeaveRequest leave, AppUser owner, LeaveStatus step)
    {
        if (step == LeaveStatus.PendingManager)
        {
            UserContactRow? manager = await GetDepartmentManagerAsync(owner);

            if (manager is not null)
            {
                return [manager];
            }

            // (YENİ) Departmanın aktif yöneticisi yok (hesabı kapandı ya da yönetici kaldırıldı): İK karar verir.
            // İK'nın kararı iki adımın yerine geçer (DecideLeaveRequestHandler). Aktif yönetici varken İK bu adımda karar VEREMEZ.
            return await GetHumanResourcesApproversAsync(leave.CompanyId, owner.Id);
        }

        if (step == LeaveStatus.PendingHumanResources)
        {
            return await GetHumanResourcesApproversAsync(leave.CompanyId, owner.Id);
        }

        return [];
    }

    // (YENİ) Bu kişi, bu talep için İK yetkisi kullanabilir mi? (başlamış izni iptal etme ve kısaltma)
    // İK onaylayıcılarıyla aynı kural: talep sahibi dışındaki aktif İK, İK yoksa müdür.
    public async Task<bool> IsHumanResourcesApproverAsync(Guid companyId, Guid ownerId, Guid userId)
    {
        IReadOnlyList<UserContactRow> approvers = await GetHumanResourcesApproversAsync(companyId, ownerId);
        return approvers.Any(a => a.Id == userId);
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