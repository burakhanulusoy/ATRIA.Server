using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

/// <summary>
/// Departman. Ofis haritasında bir KAT olarak görünür (Yazılım = Kat 3 gibi).
/// Sadece içinde kimse yokken silinebilir.
/// </summary>
public class Department : CompanyEntity
{
    /// <summary>Departman adı. Örnek: "Maliye".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Kat numarası (1'den başlar). Departmanlar ofis haritasında bu sırayla kat olarak görünür.
    /// Zemin kattaki "Lobi" departman değildir: herkesin ortak alanıdır, silinemez, burada tutulmaz.
    /// </summary>
    public int Floor { get; set; }

    /// <summary>Kişi kapasitesi. Kapasite, departmandaki kişi sayısının altına düşürülemez.</summary>
    public int Capacity { get; set; }

    // Departman yöneticisi (ManagerId) ve kişiler, AppUser'ı yazınca bir sonraki adımda eklenecek.

    // ---------- YÖNETİCİ VE KİŞİLER (YENİ) ----------

    // Departman yöneticisi: izinlerde ilk onayı verir, departman raporlarını görür. Yeni açılan departmanda boş olabilir.
    public Guid? ManagerId { get; set; }
    public AppUser? Manager { get; set; }

    // Departmandaki kişiler. Kapasite kontrolü ve "içinde kimse varken silinmez" kuralı bu listeye bakar.
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<DeskGroup> DeskGroups { get; set; } = [];   // Kat düzeni

}