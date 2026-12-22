using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir servisin bir andaki kontrol sonucu (Sistem durumu, Y1). 5 dakikada bir, servis başına bir satır.
// BaseEntity'den türemiyor: satırlar değişmez, 8 gün sonra gerçekten silinir; soft delete ve UpdatedAt gereksiz.
// Şirketi yok: bütün Atria'nın durumu, sadece uygulama sahibi görür.
// Kararlar: proje notları, "Atria Yönetim paneli kararları (22 Aralık 2026)".
public class ServiceHealthSample
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public MonitoredService Service { get; set; }
    public DateTime CheckedAt { get; set; }        // UTC; aynı turdaki bütün servislerde aynı
    public ServiceHealthStatus Status { get; set; }
    public int ResponseMs { get; set; }
    public string? Error { get; set; }             // Sadece Down'da: kısa hata metni
}