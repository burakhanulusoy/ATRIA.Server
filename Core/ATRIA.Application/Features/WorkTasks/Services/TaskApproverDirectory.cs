namespace ATRIA.Application.Features.WorkTasks.Services;

// "Bu toplantı görevini KİM onaylar?" kuralının KENDİSİ (LeaveApproverDirectory ile aynı yapı).
// Veritabanına gitmez: şirketin aktif müdürleri, departmanların aktif yöneticileri ve görevi verenlerden hesabı aktif olanlar
// bir kez yüklenir (TaskApproverResolver.LoadAsync), sonra her görev için bellekte sorulur.
// Onaylayıcı veritabanına YAZILMAZ: her seferinde o anki duruma göre hesaplanır. Bu yüzden departman yöneticisi değişince
// ya da görevi veren şirketten ayrılınca bekleyen onaylar kendiliğinden doğru kişiye geçer.
//
// Kural sırası (14 Aralık 2026 kararı), ilk uyan geçerli:
//   1) Görev müdürün ya da kendi departmanının yöneticisinin kendisine aitse: onay yok ("Yaptım" = "Yapıldı")
//   2) Kişinin departmanının aktif yöneticisi onaylar
//   3) Yoksa görevi veren onaylar (kendine verdiyse onay yok)
//   4) Görevi veren de aktif değilse müdür onaylar
// İK görev onayında rol almaz.
public class TaskApproverDirectory(
    IReadOnlySet<Guid> managerIds,                              // Aktif müdürler
    IReadOnlyDictionary<Guid, Guid> departmentManagerIds,      // DepartmanId -> aktif yöneticisi
    IReadOnlySet<Guid> activeAssignerIds)                       // Görevi verenlerden hesabı aktif olanlar
{
    // Kurala göre onaylayıcılar. Boş liste: onay gerekmiyor ("Yaptım" doğrudan "Yapıldı").
    // Birden fazla kişi dönebilir (4. kuralda şirketin birden fazla müdürü): herhangi biri onaylar.
    public IReadOnlyList<Guid> GetApprovers(Guid assigneeId, Guid? assigneeDepartmentId, Guid? assignedById)
    {
        Guid? departmentManagerId = GetDepartmentManagerId(assigneeDepartmentId);

        // 1) Müdürün ya da departman yöneticisinin kendi görevi
        if (managerIds.Contains(assigneeId) || departmentManagerId == assigneeId)
        {
            return [];
        }

        // 2) Departmanın aktif yöneticisi
        if (departmentManagerId is Guid managerId)
        {
            return [managerId];
        }

        // 3) Görevi veren (kendine verdiyse onay yok)
        if (assignedById is null || assignedById == assigneeId)
        {
            return [];
        }

        if (activeAssignerIds.Contains(assignedById.Value))
        {
            return [assignedById.Value];
        }

        // 4) Görevi veren de aktif değil: müdür
        return GetManagersExcept(assigneeId);
    }

    // ONAY BEKLEYEN görevin onaylayıcıları: hiç sahipsiz kalmaz.
    // Kural "onay yok" diyorsa (kişi onay beklerken departman yöneticisi oldu) karar müdüre düşer.
    public IReadOnlyList<Guid> GetApproversForWaitingTask(Guid assigneeId, Guid? assigneeDepartmentId, Guid? assignedById)
    {
        IReadOnlyList<Guid> approvers = GetApprovers(assigneeId, assigneeDepartmentId, assignedById);
        return approvers.Count > 0 ? approvers : GetManagersExcept(assigneeId);
    }

    // Bu kişinin yöneticisi olduğu departman (ekibin görevleri sayfasının kapsamı). Yoksa null.
    public Guid? GetManagedDepartmentId(Guid userId)
    {
        foreach (KeyValuePair<Guid, Guid> pair in departmentManagerIds)
        {
            if (pair.Value == userId)
            {
                return pair.Key;
            }
        }

        return null;
    }

    private Guid? GetDepartmentManagerId(Guid? departmentId)
    {
        if (departmentId is Guid id && departmentManagerIds.TryGetValue(id, out Guid managerId))
        {
            return managerId;
        }

        return null;
    }

    private List<Guid> GetManagersExcept(Guid userId)
    {
        return managerIds.Where(id => id != userId).ToList();
    }
}