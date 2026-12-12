using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Services;

// "Bu talep şu an KİMİN onayını bekliyor?" sorusunun cevabı.
// Kuralın kendisi LeaveApproverDirectory'de; bu sınıf onu veritabanından doldurur ve tek talep için kısayollar sunar.
// Kullananlar: onay/ret (yetki), iptal ve kısaltma (İK yetkisi), bildirimler (alıcılar), listeler ve takvim.
// Kural değişirse tek yerde değişir; yetki, bildirim ve ekranlar asla ayrışmaz.
public class LeaveApproverResolver(
    IRepository<Department> departmentRepository,
    IUserReadService userReadService)
{
    // Şirketin onaylayıcı rehberi: aktif İK'lar, aktif müdürler ve her departmanın aktif yöneticisi.
    // Listeler ve takvim bunu bir kez yükleyip her talep için kullanır.
    public async Task<LeaveApproverDirectory> LoadAsync(Guid companyId)
    {
        IReadOnlyList<UserContactRow> humanResources = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.HumanResources);
        IReadOnlyList<UserContactRow> managers = await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager);

        // Departmanlar yöneticileriyle (şirket filtresi otomatik). Hesabı aktif olmayan yönetici sayılmaz.
        List<Department> departments = await departmentRepository.GetAllAsync(d => d.Manager);
        var departmentManagers = new Dictionary<Guid, UserContactRow>();

        foreach (Department department in departments)
        {
            AppUser? manager = department.Manager;

            if (manager is not null && manager.Status == AccountStatus.Active)
            {
                departmentManagers[department.Id] = new UserContactRow(manager.Id, manager.FullName, manager.Email ?? string.Empty);
            }
        }

        return new LeaveApproverDirectory(humanResources, managers, departmentManagers);
    }

    // ---------- TEK TALEP İÇİN KISAYOLLAR ----------

    // Talebin şu anki adımında karar verebilecek kişiler. Talep onay beklemiyorsa boş liste.
    public async Task<IReadOnlyList<UserContactRow>> GetCurrentApproversAsync(LeaveRequest leave, AppUser owner)
    {
        return await GetApproversAsync(leave, owner, leave.Status);
    }

    // Verilen adımın onaylayıcıları (iptalden sonra "talep iptalden önce kimin onayındaydı?" sorusu için)
    public async Task<IReadOnlyList<UserContactRow>> GetApproversAsync(LeaveRequest leave, AppUser owner, LeaveStatus step)
    {
        LeaveApproverDirectory directory = await LoadAsync(leave.CompanyId);
        return directory.GetApprovers(step, owner.Id, owner.DepartmentId);
    }

    // Talep sahibinin departmanının aktif yöneticisi. Yoksa ya da kişinin kendisiyse null.
    public async Task<UserContactRow?> GetDepartmentManagerAsync(AppUser owner)
    {
        if (owner.CompanyId is null)
        {
            return null;
        }

        LeaveApproverDirectory directory = await LoadAsync(owner.CompanyId.Value);
        return directory.GetDepartmentManager(owner.Id, owner.DepartmentId);
    }

    // Bu kişi, bu talep için İK yetkisi kullanabilir mi? (başlamış izni iptal etme ve kısaltma)
    public async Task<bool> IsHumanResourcesApproverAsync(Guid companyId, Guid ownerId, Guid userId)
    {
        LeaveApproverDirectory directory = await LoadAsync(companyId);
        return directory.GetHumanResourcesApprovers(ownerId).Any(a => a.Id == userId);
    }
}