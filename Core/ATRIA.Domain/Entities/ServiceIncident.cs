using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir servisin kesintisi: üst üste 2 kontrolde cevap vermeyince açılır, cevap verince kapanır (Sistem durumu, Y1).
// Uyarı e-postaları burada işaretlenir: uygulama yeniden başlasa da aynı kesinti için ikinci e-posta gitmez.
// 1 yıl saklanır. BaseEntity'den türememe sebebi ServiceHealthSample ile aynı.
public class ServiceIncident
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public MonitoredService Service { get; set; }
    public DateTime StartedAt { get; set; }           // İlk başarısız kontrol (UTC)
    public DateTime? EndedAt { get; set; }            // Cevap verdiği ilk kontrol; boşsa kesinti sürüyor
    public string? Error { get; set; }

    public DateTime? AlertSentAt { get; set; }        // "Cevap vermiyor" e-postası
    public DateTime? RecoverySentAt { get; set; }     // "Yeniden çalışıyor" e-postası
}