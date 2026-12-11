using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Infrastructure;

// Kişiler listesini Excel dosyasına çevirir. Dosya biçimi Infrastructure'ın işi (ClosedXML).
public interface IPeopleExcelExporter
{
    byte[] Export(PeopleExcelReport report);
}

// Dosyaya girecek her şey. GeneratedAt: Türkiye saatiyle oluşturulma zamanı.
// Dosyaya girecek her şey. GeneratedAt: Türkiye saatiyle oluşturulma zamanı.
// CompanyLogo: PNG/JPG içeriği; yoksa null (başlık logosuz yazılır).
public record PeopleExcelReport(
    string CompanyName,
    string FilterDescription,
    DateTime GeneratedAt,
    IReadOnlyList<PersonExportRow> Rows,
    byte[]? CompanyLogo);
