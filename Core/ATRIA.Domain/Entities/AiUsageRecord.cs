using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Yapay zekâya giden bir isteğin masrafı. Sonradan DEĞİŞMEZ (AuditInterceptor engeller): fiyat değişse de eski tutar kalır.
// Sorunun, cevabın ve konuşmanın kendisi buraya YAZILMAZ. BaseEntity'den bu yüzden türemiyor (güncelleme ve soft delete yok).
public class AiUsageRecord
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }              // UTC

    public Guid? CompanyId { get; set; }                 // Boş: uygulama sahibinin denemesi
    public AiJob Job { get; set; }
    public string Model { get; set; } = string.Empty;    // Cevabı veren model (yedek olabilir)
    public bool IsFallback { get; set; }

    // Anahtarın Id'si ve o anki adı. İlişki (FK) yok: denenip vazgeçilen anahtarın kaydı hiç oluşmaz.
    public Guid? ApiKeyId { get; set; }
    public string ApiKeyName { get; set; } = string.Empty;

    // Miktar: ses için saniye, diğerleri için token
    public decimal AudioSeconds { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }

    // İstek anındaki fiyat ve tutar (dolar)
    public decimal InputPrice { get; set; }
    public decimal? OutputPrice { get; set; }
    public decimal CostUsd { get; set; }
}