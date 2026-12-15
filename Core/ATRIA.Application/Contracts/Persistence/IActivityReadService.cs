namespace ATRIA.Application.Contracts.Persistence;

// Aktiflik kayıtlarının arka plan sorguları. HTTP isteği yok, şirket filtresi kapalı; bütün şirketlere bakar.
public interface IActivityReadService
{
    // Son kaydı "çıktı" OLMAYAN kişiler: oturumu açık kalmış (sunucu çökünce "çıktı" yazılamamış).
    // Sunucu açılırken bunlara "çıktı" yazılır.
    Task<IReadOnlyList<OpenActivitySession>> GetOpenSessionsAsync(CancellationToken cancellationToken = default);

    // Şirketlerin "uzakta sayılma" süresi (dakika): şirket Id -> dakika
    Task<IReadOnlyDictionary<Guid, int>> GetAwayAfterMinutesByCompanyAsync(CancellationToken cancellationToken = default);
}

public record OpenActivitySession(Guid UserId, Guid CompanyId);