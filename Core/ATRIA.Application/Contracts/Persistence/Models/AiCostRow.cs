using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Yapay zekâ masrafı, veritabanında toplanmış: şirket, iş, model, anahtar ve gün başına tek satır.
// CompanyId boş: uygulama sahibinin panelden yaptığı denemeler. Day: Türkiye günü.
public record AiCostRow(
    Guid? CompanyId,
    AiJob Job,
    string Model,
    Guid? ApiKeyId,
    string ApiKeyName,
    DateOnly Day,
    int RequestCount,
    decimal CostUsd);