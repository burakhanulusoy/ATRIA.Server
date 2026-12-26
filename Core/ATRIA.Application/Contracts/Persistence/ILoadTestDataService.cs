namespace ATRIA.Application.Contracts.Persistence;

// SADECE GELİŞTİRME: ekranların kalabalıkta ne kadar hızlı olduğunu ölçmek için sahte veri. Kişilerin hepsi uydurma.
// İki parça, sırayla: önce şirketler, kişiler ve mesajlar (GenerateAsync), sonra iş verisi (AddActivityAsync).
public interface ILoadTestDataService
{
    // Bağlı veritabanı yük testi veritabanı mı? Değilse veri üretilmez.
    bool IsLoadTestDatabase();

    // 1. parça daha önce üretilmiş mi?
    Task<bool> IsFilledAsync(CancellationToken cancellationToken = default);

    // 100 şirket, 5.000 kişi, 2 yıla yayılmış 3 milyon mesaj.
    // Hepsi tek işlemde yazılır: yarıda kesilirse hiçbiri kalmaz. Birkaç dakika sürebilir.
    // password: bütün sahte kişilerin şifresi (seed şifresi)
    Task<LoadTestDataResult> GenerateAsync(string password, CancellationToken cancellationToken = default);

    // 2. parça daha önce üretilmiş mi?
    Task<bool> HasActivityAsync(CancellationToken cancellationToken = default);

    // Var olan sahte kişilere yaklaşık 6,7 milyon satır: izin, toplantı, görev, görüşme, bildirim, işlem kaydı, rapor özeti.
    // Bu da tek işlemde yazılır.
    Task<LoadTestActivityResult> AddActivityAsync(CancellationToken cancellationToken = default);
}

public record LoadTestDataResult(
    int Companies,
    int People,
    int Conversations,
    int Messages,
    int DurationSeconds);

public record LoadTestActivityResult(IReadOnlyList<LoadTestTableResult> Tables, int DurationSeconds);

public record LoadTestTableResult(string Table, int Rows);