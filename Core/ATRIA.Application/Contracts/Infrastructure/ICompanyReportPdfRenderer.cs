using ATRIA.Application.Features.Reports.Results;

namespace ATRIA.Application.Contracts.Infrastructure;

// Şirket raporunu PDF'e çevirir (QuestPDF, Infrastructure'da). İçerik ekrandaki şirket raporuyla aynı hesap.
public interface ICompanyReportPdfRenderer
{
    byte[] Render(CompanyReportDocument document);
}

// GeneratedAt: Türkiye saatiyle oluşturulma zamanı ("Şu an ofiste" bu ana göre). ScopeName: "Tüm şirket" ya da departman adı.
// PreparedBy: "Ad Soyad (Rol)". CompanyLogo: PNG/JPG; yoksa null.
public record CompanyReportDocument(
    string CompanyName,
    byte[]? CompanyLogo,
    DateTime GeneratedAt,
    string PreparedBy,
    string ScopeName,
    CompanyReportResult Report);