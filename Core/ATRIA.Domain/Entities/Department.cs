using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Departman. Ofis haritasında bir KAT olarak görünür (Yazılım = Kat 3 gibi).
// Sadece içinde kimse yokken silinebilir.
public class Department : CompanyEntity
{
    // Departman adı. Örnek: "Maliye".
    public string Name { get; set; } = string.Empty;

    // Kat numarası (1'den başlar). Departmanlar ofis haritasında bu sırayla kat olarak görünür.
    // Zemin kattaki "Lobi" departman değildir: herkesin ortak alanıdır, silinemez, burada tutulmaz.
    public int Floor { get; set; }

    // Kişi kapasitesi. Kapasite, departmandaki kişi sayısının altına düşürülemez.
    public int Capacity { get; set; }

    // Departman yöneticisi (ManagerId) ve kişiler, AppUser'ı yazınca bir sonraki adımda eklenecek.

    // ---------- YÖNETİCİ VE KİŞİLER ----------

    // Departman yöneticisi: izinlerde ilk onayı verir, departman raporlarını görür. Yeni açılan departmanda boş olabilir.
    public Guid? ManagerId { get; set; }
    public AppUser? Manager { get; set; }

    // Departmandaki kişiler. Kapasite kontrolü ve "içinde kimse varken silinmez" kuralı bu listeye bakar.
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<DeskGroup> DeskGroups { get; set; } = [];   // Kat düzeni

}