using Microsoft.AspNetCore.Identity;

namespace ATRIA.Domain.Entities;

// Rol. 5 sabit rol var (RoleNames), bütün şirketlerde ortak. Şirkete özel rol yok.
// IdentityRole<Guid>: Name, NormalizedName gibi alanlar oradan gelir; <Guid> = Id'nin tipi.
public class AppRole : IdentityRole<Guid>
{
    // Id'yi BaseEntity'deki gibi zamana göre sıralı Guid v7 yapıyoruz
    public AppRole() => Id = Guid.CreateVersion7();

    // Ekranda görünen Türkçe ad: "Departman yöneticisi". Name ise kodda kullanılan sabit ad: "DepartmentManager"
    public string DisplayName { get; set; } = string.Empty;
}