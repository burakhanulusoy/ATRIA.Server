using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Infrastructure;

// İşlem kaydını Excel dosyasına çevirir (tek sayfa "Kayıtlar"). Dosya biçimi Infrastructure'ın işi (ClosedXML).
public interface IAuditLogExcelExporter
{
    byte[] Export(AuditLogExcelReport report);
}

// Dosyaya girecek her şey, ekrana hazır hâlde. GeneratedAt: Türkiye saatiyle oluşturulma zamanı.
// CompanyLogo: PNG/JPG içeriği; yoksa null (başlık logosuz yazılır).
public record AuditLogExcelReport(
    string CompanyName,
    string FilterDescription,
    DateTime GeneratedAt,
    IReadOnlyList<AuditLogExcelRow> Rows,
    byte[]? CompanyLogo);

// Bir kayıt satırı: metinler Türkçe, zaman Türkiye saati, değişiklikler ve ek bilgiler satır satır metin
public record AuditLogExcelRow(
    string Number,
    DateTime OccurredAt,
    string Title,
    string EventCode,
    string CategoryName,
    AuditSeverity Severity,
    string SeverityName,
    string ActorName,
    string ActorRole,
    string TargetName,
    string? TargetDetail,
    string? Summary,
    string Changes,
    string Details,
    string IpAddress,
    string? Device);