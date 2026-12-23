using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Uygulama sahibinin şirketler ekranı ve abonelik gece işi için sorgular (O2).
// Şirketler tablosunda şirket filtresi yok; kullanıcı sorgularında şirket AÇIKÇA verilir (AppUser'da filtre yok).
// Şirketlerin içeriğine (mesaj, toplantı, belge, rapor) bakan bir sorgu buraya YAZILMAZ: uygulama sahibi onları göremez.
public interface ICompanyAdminStore
{
    // Bütün şirketler: kimlik, abonelik, koltuk sayısı ve ilk müdürün adı. Liste ve özet kartları bellekte hesaplanır.
    Task<IReadOnlyList<CompanyAdminRow>> GetCompanyRowsAsync(CancellationToken cancellationToken = default);

    // Şirketin ilk müdürü (en eski açılan; aktif ya da ilk girişi bekleyen). Yoksa null.
    Task<CompanyManagerRow?> GetFirstManagerAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Müdürün son güvenlik bildirimi ve e-postasını başkasının değiştirdiği an. Giriş bilgileri uygulama sahibince yeniden
    // gönderildiyse ondan önceki e-posta değişikliği sayılmaz (adres o sırada müdürle doğrulandı).
    Task<ManagerSecurityRow> GetManagerSecurityAsync(Guid companyId, Guid managerId, CancellationToken cancellationToken = default);

    // E-posta gidecek müdürler (aktif ve ilk girişi bekleyen)
    Task<IReadOnlyList<UserContactRow>> GetManagerContactsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Şirkette ilk girişini tamamlamış (Aktif) biri var mı? Askıdan çıkınca Aktif mi Kurulumda mı olacağını söyler.
    Task<bool> HasActiveUserAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Şirketteki herkesin oturumlarını kapatır: refresh token'lar iptal, güvenlik damgaları yenilenir (en geç 1 dakikada
    // bütün açık oturumlar düşer). Kişilerin Id'lerini döner (damga önbelleğini temizlemek ve sinyal göndermek için).
    // Çağıranın işleminin (transaction) içinde çalışır; SaveChanges'i beklemez, doğrudan veritabanına yazar.
    Task<IReadOnlyList<Guid>> EndAllSessionsAsync(Guid companyId, DateTime nowUtc, CancellationToken cancellationToken = default);
}