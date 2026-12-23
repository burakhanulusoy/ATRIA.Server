using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir işte kullanılan model. Her değişiklik YENİ satırdır, eskisi EndedAt ile kapanır: "önceki modele dön" buradan çalışır.
// Bir işin hiç satırı yoksa AiModelDefaults'taki model kullanılır.
public class AiModelSetting : BaseEntity
{
    public AiJob Job { get; set; }
    public string Model { get; set; } = string.Empty;   // "gpt-6.2-sol"

    // Dolar. Ses: InputPrice dakika başına, OutputPrice boş. Diğerleri: 1 milyon token başına.
    public decimal InputPrice { get; set; }
    public decimal? OutputPrice { get; set; }

    public string? FallbackModel { get; set; }          // Ana model cevap vermezse; boş olabilir

    public DateTime? EndedAt { get; set; }              // Boşsa kullanılan model
}