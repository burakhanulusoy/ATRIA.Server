namespace ATRIA.Application.Contracts.Infrastructure;

// Özlük belgelerinin depolandığı yer (AWS S3, KAPALI bucket).
// "key": dosyanın depodaki yolu, örn. "companies/{şirketId}/employees/{kişiId}/documents/{belgeId}.pdf"
public interface IDocumentStorage
{
    // Dosyayı yükler. Aynı key'e tekrar yüklenirse üzerine yazar (biz her belgeye yeni key verdiğimiz için olmayacak).
    Task UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default);

    // Dosyayı açmak için kısa süreli imzalı link üretir.
    // fileName: tarayıcının göstereceği/indireceği ad ("kimlik_onur_demirtas.pdf").
    Task<string> GetDownloadUrlAsync(string key, string fileName, TimeSpan validFor);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}