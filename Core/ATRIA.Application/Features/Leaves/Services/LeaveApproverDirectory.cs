using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Services;

// "Kim onaylar?" kuralının KENDİSİ. Veritabanına gitmez: şirketin aktif İK'ları, müdürleri ve
// departman yöneticileri bir kez yüklenir (LeaveApproverResolver.LoadAsync), sonra her talep için bellekte sorulur.
// Faydası: onay bekleyenler listesi ve takvim 50 talep için 50 kez veritabanına gitmez; tek talepte de aynı kural çalışır.
//
// Kural:
//   Yönetici adımı: talep sahibinin departmanının AKTİF yöneticisi (kendisi değilse).
//                   Aktif yönetici yoksa İK adımının onaylayıcıları karar verir.
//   İK adımı:       talep sahibi dışındaki aktif İK çalışanları; hiç yoksa müdür (talep sahibi değilse).
public class LeaveApproverDirectory(
    IReadOnlyList<UserContactRow> humanResources,
    IReadOnlyList<UserContactRow> managers,
    IReadOnlyDictionary<Guid, UserContactRow> departmentManagers)   // DepartmanId → aktif yöneticisi
{
    // Verilen adımın onaylayıcıları
    public IReadOnlyList<UserContactRow> GetApprovers(LeaveStatus step, Guid ownerId, Guid? ownerDepartmentId)
    {
        if (step == LeaveStatus.PendingManager)
        {
            UserContactRow? manager = GetDepartmentManager(ownerId, ownerDepartmentId);

            if (manager is not null)
            {
                return [manager];
            }

            // Aktif yönetici yok: İK karar verir (İK'nın kararı iki adımın yerine geçer)
            return GetHumanResourcesApprovers(ownerId);
        }

        if (step == LeaveStatus.PendingHumanResources)
        {
            return GetHumanResourcesApprovers(ownerId);
        }

        return [];
    }

    // Bu kişi bu adımın onaylayıcısı mı?
    public bool IsApprover(Guid userId, LeaveStatus step, Guid ownerId, Guid? ownerDepartmentId)
    {
        return GetApprovers(step, ownerId, ownerDepartmentId).Any(a => a.Id == userId);
    }

    // Talep sahibinin departmanının aktif yöneticisi. Yoksa ya da kişinin kendisiyse null.
    public UserContactRow? GetDepartmentManager(Guid ownerId, Guid? ownerDepartmentId)
    {
        if (ownerDepartmentId is null || !departmentManagers.TryGetValue(ownerDepartmentId.Value, out UserContactRow? manager))
        {
            return null;
        }

        if (manager.Id == ownerId)
        {
            return null;
        }

        return manager;
    }

    // İK yetkisini kullanabilenler: talep sahibi dışındaki aktif İK; hiç yoksa müdür
    public IReadOnlyList<UserContactRow> GetHumanResourcesApprovers(Guid ownerId)
    {
        List<UserContactRow> approvers = humanResources.Where(u => u.Id != ownerId).ToList();

        if (approvers.Count > 0)
        {
            return approvers;
        }

        return managers.Where(u => u.Id != ownerId).ToList();
    }

    // Bu kişinin yöneticisi olduğu departman (takvimde departman yöneticisinin kapsamı). Yoksa null.
    public Guid? GetManagedDepartmentId(Guid userId)
    {
        foreach (KeyValuePair<Guid, UserContactRow> pair in departmentManagers)
        {
            if (pair.Value.Id == userId)
            {
                return pair.Key;
            }
        }

        return null;
    }
}