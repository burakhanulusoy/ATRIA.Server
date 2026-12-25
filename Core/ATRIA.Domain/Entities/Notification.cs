using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Zildeki bir bildirim. Sadece sahibi görür (müdür dahil başka kimse göremez), izin türü ve ret gerekçesi yazılmaz.
// CompanyEntity'den türemiyor: uygulama sahibinin de zili var ve onun şirketi yok. Her sorguda kişi koşulu ELLE yazılır.
public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? CompanyId { get; set; }    // Uygulama sahibinde boş

    public NotificationKind Kind { get; set; }

    // Gönderildiği andaki metin: sonradan ad ya da tarih değişse de bildirim aynı okunur
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    // Basınca açılacak kayıt (örneğin izin talebi). Boşsa türün sayfası açılır.
    public Guid? TargetId { get; set; }

    // Sadece birleşen bildirimde dolu: bekleyen iş sayısı. 0 ise işler bitmiştir.
    public int? ItemCount { get; set; }

    // Listedeki yeri ve ekrandaki saati (UTC). Birleşen bildirime yeni iş gelince yenilenir, satır üste çıkar.
    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }   // UTC; boşsa mavi nokta görünür
}