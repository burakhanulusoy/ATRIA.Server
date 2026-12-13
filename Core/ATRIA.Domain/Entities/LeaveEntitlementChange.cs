using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Yıllık izin HAKKININ değişiklik kaydı. Her değişiklik ayrı satır; hiç değiştirilmez, silinmez.
// Örnek: Ahmet 14 → 20 gün, 2027'den itibaren, gerekçe "Kıdem 5 yılı geçti", değiştiren Gül Kara (İK).
// Bakiye hesabı bu kayıtlarla geçmiş yılların hakkını bulur: 2027'deki artış 2026 hesabını DEĞİŞTİRMEZ.
public class LeaveEntitlementChange : CompanyEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int OldDays { get; set; }
    public int NewDays { get; set; }
    public int EffectiveYear { get; set; }         // Yeni hak bu yıldan itibaren geçerli
    public string Reason { get; set; } = string.Empty;

    // Değiştiren ve o anki adı/rolü (geçmiş değişmez kuralı)
    public Guid ChangedById { get; set; }
    public AppUser ChangedBy { get; set; } = null!;
    public string ChangedByName { get; set; } = string.Empty;
    public string ChangedByRole { get; set; } = string.Empty;
}