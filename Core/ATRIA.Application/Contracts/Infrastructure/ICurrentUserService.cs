namespace ATRIA.Application.Contracts.Infrastructure;

// "Şu an isteği yapan kim?" sorusunun cevabı.
// Arayüz Application'da, içi (uygulaması) Infrastructure'da. Neden?
// Application HTTP'yi, token'ı, HttpContext'i bilmemeli; sadece "bana kullanıcı Id'sini ver" der.
// Bilginin NEREDEN geldiğini Infrastructure bilir. Bu, Onion mimarisinin temel kuralı:
// iç katman (Application) dış katmana (Infrastructure) bağımlı olmaz, sadece arayüz tanımlar.
public interface ICurrentUserService
{
    Guid? UserId { get; }        // Giriş yapılmadıysa boş
    Guid? CompanyId { get; }     // Uygulama sahibinde ve giriş yapılmadıysa boş
    bool IsAuthenticated { get; }
    bool IsInRole(string role);  // Kullanım: _currentUser.IsInRole(RoleNames.HumanResources)
}