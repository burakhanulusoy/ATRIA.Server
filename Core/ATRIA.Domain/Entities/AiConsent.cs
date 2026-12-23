using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Müdürün yapay zekâ yazısına verdiği her karar AYRI satırdır, eskisi değiştirilmez: kim, ne zaman, metnin hangi
// sürümünü kabul etti sonradan gösterilebilsin. Geçerli karar en yeni satırdır. Şirket koşulu ELLE yazılır.
public class AiConsent : BaseEntity
{
    public Guid CompanyId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;   // Karar anındaki adı
    public AiConsentDecision Decision { get; set; }
    public int NoticeVersion { get; set; }                 // AiConsentNotice.CurrentVersion
}