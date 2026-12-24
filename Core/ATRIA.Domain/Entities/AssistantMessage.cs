using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Atria Asistan'ın kişiye özel sohbetindeki bir mesaj. Kişinin kendisinden başka kimse göremez (müdür dahil).
// Diğer sohbetlerden ayrı tabloda: karşı taraf, yanıt, tepki, dosya yok; 90 gün sonra gerçekten silinir.
public class AssistantMessage : CompanyEntity
{
    // Sohbetin sahibi
    public Guid UserId { get; set; }

    // Veritabanının verdiği artan sıra numarası: sayfalama ve "buraya kadar okudum"
    public long Sequence { get; set; }

    public AssistantMessageKind Kind { get; set; }

    // Başlık, satırlar ve düğme (JSON), ŞİFRELİ. AssistantMessageCodec yazar ve okur.
    public string Content { get; set; } = string.Empty;

    // Onay mesajında görevi bitiren kişi: aynı kişinin okunmamış mesajı bununla bulunup birleştirilir
    public Guid? AboutUserId { get; set; }

    public DateTime? ReadAt { get; set; }   // UTC; boşsa okunmadı
}