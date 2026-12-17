using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Constants;

// Bir işlem kaydı olayının tanımı: kod, kategori, varsayılan önem ve Türkçe başlık. Hepsi AuditEvents'te.
// Rule: Kritik güvenlik olaylarında ayrıntı panelindeki "Kural:" satırı (uyarının neden yazıldığı); diğerlerinde boş.
public record AuditEventDefinition(string Code, AuditCategory Category, AuditSeverity Severity, string Title, string? Rule = null);