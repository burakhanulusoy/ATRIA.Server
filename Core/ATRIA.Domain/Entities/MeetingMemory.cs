using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir toplantının aranabilir hâli: özetteki her maddenin anlamını gösteren sayılar. Toplantı başına tek satır.
// Asıl metin burada YOK, MeetingSummary'de durur. Bu satır silinse de saatlik iş yeniden hazırlar.
public class MeetingMemory : CompanyEntity
{
    public Guid MeetingId { get; set; }

    // Hangi modelle hazırlandı. Farklı modellerin sayıları karşılaştırılamaz: model değişince yeniden hazırlanır.
    public string Model { get; set; } = string.Empty;

    // Şifreli (MeetingVectors biçiminde): sayılardan metnin ne hakkında olduğu tahmin edilebilir
    public string Vectors { get; set; } = string.Empty;

    // UTC. Özet bundan sonra düzeltildiyse satır eskimiştir.
    public DateTime BuiltAt { get; set; }
}