namespace ATRIA.Application.Contracts.Persistence;

// SADECE GELİŞTİRME: ekranların kalabalıkta ne kadar hızlı olduğunu ölçmek için sahte veri.
// 100 şirket, 5.000 kişi, 2 yıla yayılmış 3 milyon mesaj. Kişilerin hepsi uydurma.
public interface ILoadTestDataService
{
    // Bağlı veritabanı yük testi veritabanı mı? Değilse veri üretilmez.
    bool IsLoadTestDatabase();

    // Veri daha önce üretilmiş mi?
    Task<bool> IsFilledAsync(CancellationToken cancellationToken = default);

    // Hepsi tek işlemde yazılır: yarıda kesilirse hiçbiri kalmaz. Birkaç dakika sürebilir.
    // password: bütün sahte kişilerin şifresi (seed şifresi)
    Task<LoadTestDataResult> GenerateAsync(string password, CancellationToken cancellationToken = default);
}

public record LoadTestDataResult(
    int Companies,
    int People,
    int Conversations,
    int Messages,
    int DurationSeconds);