using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir kattaki masa grubu ("Backend", "Ürün ve tasarım"). Kat düzeni ekranında oluşturulur.
// Kim hangi masada oturuyor: AppUser.DeskGroupId + AppUser.DeskIndex.
public class DeskGroup : CompanyEntity
{
    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int DeskCount { get; set; } = 4;     // 2–8; ofiste 2'li sıralar halinde çizilir
    public int SortOrder { get; set; }          // Kattaki sırası (soldan sağa, yukarıdan aşağı)

    public ICollection<AppUser> Users { get; set; } = [];
}