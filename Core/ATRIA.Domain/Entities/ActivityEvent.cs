using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Raporların ham verisi: kişinin aktiflik durumunun DEĞİŞTİĞİ an ("09:12 aktif oldu", "10:40 uzakta oldu", "18:05 çıktı").
// Her dakika değil sadece değişimler yazılır (proje kararı). Gün sonunda kişi başına bir özet satırı üretilir; raporlar
// özetten okur (Raporlar 2. adım). Ham kayıtlar şirketin ayarı kadar (varsayılan 90 gün) tutulur, sonra silinir (KVKK).
// Mesai dışı da yazılır; mesai saatlerine göre süzme özet hesaplanırken yapılır (mesai ayarı sonradan değişebilir).
public class ActivityEvent : CompanyEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public ActivityState State { get; set; }
    public DateTime OccurredAt { get; set; }   // UTC
}