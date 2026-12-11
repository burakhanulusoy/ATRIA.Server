namespace ATRIA.Application.Contracts.Persistence;

// Kullanıcılar üzerinde OKUMA sorguları.
// Neden ayrı bir servis? AppUser, BaseEntity'den türemiyor (IdentityUser'dan türüyor); generic repository kullanılamıyor.
// UserManager.Users ile sayım yapsak EF Core'un async metotlarına (CountAsync) ihtiyaç olur, Application ise EF Core'u tanımıyor.
// DİKKAT: AppUser'da şirket filtresi YOK. Buradaki HER sorgu şirketi açıkça parametre olarak alır.
public interface IUserReadService
{
    // Şirkette koltuk tutan kişi sayısı (aktif + ilk girişi bekleyen). Paket sınırı (UserLimit) kontrolü için.
    Task<int> CountSeatHoldersAsync(Guid companyId, CancellationToken cancellationToken = default);
}