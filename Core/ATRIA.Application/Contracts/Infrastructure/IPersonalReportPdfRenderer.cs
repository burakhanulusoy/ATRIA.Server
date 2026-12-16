using ATRIA.Application.Features.Reports.Results;

namespace ATRIA.Application.Contracts.Infrastructure;

// Kişinin dönem raporunu PDF'e çevirir (QuestPDF, Infrastructure'da). İçerik ekrandaki Raporum ile aynı hesap.
public interface IPersonalReportPdfRenderer
{
    byte[] Render(PersonalReportDocument document);
}

// GeneratedAt: Türkiye saatiyle oluşturulma zamanı. CompanyLogo: PNG/JPG; yoksa null.
// ReportTitle: Raporum'da "Kişisel Çalışma Raporu", yöneticinin kişi raporunda "Çalışma Raporu".
// PreparedBy: yöneticinin kişi raporunda "Ad Soyad (Rol)"; altta "Hazırlayan" satırı. Raporum'da null.
public record PersonalReportDocument(
    string CompanyName,
    byte[]? CompanyLogo,
    DateTime GeneratedAt,
    string PersonName,
    string PersonTitle,
    string? DepartmentName,
    PersonalReportResult Report,
    string ReportTitle = "Kişisel Çalışma Raporu",
    string? PreparedBy = null);


