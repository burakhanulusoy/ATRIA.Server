using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.CompanySettings.Services;

// Şirket logosunu dosyalara (Excel, PDF) gömmek için indirir. Kişiler Excel'i, toplantı Excel'i ve tutanak PDF'i kullanır.
// Logo yoksa, SVG ise ya da indirilemezse null: dosya logosuz oluşur, dışa aktarma bozulmaz.
public class CompanyLogoLoader(
    IImageStorage imageStorage,
    ILogger<CompanyLogoLoader> logger)
{
    // Excel'in ve PDF'in gömebildiği resim türleri (SVG desteklenmez)
    private static readonly string[] EmbeddableImageTypes = ["image/png", "image/jpeg"];

    public async Task<byte[]?> LoadEmbeddableAsync(Company company, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(company.LogoUrl))
        {
            return null;
        }

        try
        {
            ImageFile? logo = await imageStorage.DownloadCompanyLogoAsync(company.LogoUrl, cancellationToken);
            if (logo is null || !EmbeddableImageTypes.Contains(logo.ContentType))
            {
                return null;
            }

            return logo.Content;
        }
        catch (Exception exception)
        {
            // Azure'a ulaşılamadı gibi durumlar: kayda yaz, logosuz devam et
            logger.LogWarning(exception, "Şirket logosu dosyaya eklenemedi: {CompanyId}", company.Id);
            return null;
        }
    }
}