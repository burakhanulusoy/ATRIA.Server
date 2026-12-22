using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Sistem durumu (Y1): kontrol sonuçları ve kesintiler. Şirketi olmayan iki tablo.
public interface ISystemHealthStore
{
    // Veritabanı ayakta mı? Küçük bir sorgu gönderir; ulaşamazsa hata fırlatır.
    Task PingAsync(CancellationToken cancellationToken = default);

    // Yeni sonuçları ekler; kesintileri ekler ya da günceller. Hepsi tek kayıtta (ya hepsi ya hiçbiri).
    Task SaveAsync(IReadOnlyCollection<ServiceHealthSample> samples, IReadOnlyCollection<ServiceIncident> incidents, CancellationToken cancellationToken = default);

    // Zamana göre sıralı
    Task<IReadOnlyList<HealthSampleRow>> GetSamplesSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);

    // Süren kesintiler (uygulama yeniden başlayınca kaldığı yerden devam etsin)
    Task<IReadOnlyList<ServiceIncident>> GetOpenIncidentsAsync(CancellationToken cancellationToken = default);

    // Bu tarihten sonra süren ya da biten kesintiler
    Task<IReadOnlyList<ServiceIncident>> GetIncidentsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);

    // Süresi dolanları gerçekten siler
    Task DeleteOldAsync(DateTime samplesBeforeUtc, DateTime incidentsBeforeUtc, CancellationToken cancellationToken = default);
}