using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Constants;

// Bir işlem kaydı olayının tanımı: kod, kategori, varsayılan önem ve Türkçe başlık. Hepsi AuditEvents'te.
public record AuditEventDefinition(string Code, AuditCategory Category, AuditSeverity Severity, string Title);