namespace ATRIA.Application.Contracts.Persistence;

// SADECE GELİŞTİRME: raporları gerçekçi veriyle görmek için örnek veri (proje notları, "Örnek veri kararları (16 Aralık 2026)").
// Örnek kişiler "demo." ile başlayan kullanıcı adlarıyla açılır; onlara ait her şey tek seferde silinebilir.
// Gerçek kişilere sadece aktiflik kaydı eklenir (tam saniyeli kayıtlar; gerçek kayıtlar tam saniyeye denk gelmez).
public interface IDemoDataService
{
    // Önce eski örnek veriyi siler, sonra son 30 günü (dünden geriye) baştan üretir. Bugüne dokunmaz.
    // Özet işareti sıfırlanır: çağıran, ardından gece özet işini çalıştırmalı.
    Task<DemoDataResult> GenerateAsync(Guid companyId, string password, CancellationToken cancellationToken = default);

    // Örnek kişileri ve onlara ait bütün veriyi, gerçek kişilere eklenen örnek aktifliği siler. Özet işareti sıfırlanır.
    Task<DemoDataResult> RemoveAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public record DemoDataResult(
    DateOnly From,
    DateOnly To,
    int DemoPeople,
    int PeopleWithActivity,
    int ActivityEvents,
    int Meetings,
    int Calls,
    int Leaves,
    int Tasks);