namespace ATRIA.Application.Contracts.Infrastructure;

// "Şu an isteği yapan kim?" sorusunun cevabı.
// Arayüz Application'da, uygulaması Infrastructure'da. Neden? Application HTTP'yi, token'ı, HttpContext'i bilmemeli;
// sadece "bana kullanıcı Id'sini ver" der. Nereden geldiğini Infrastructure bilir (Onion mimarisinin temel kuralı).
public interface ICurrentUserService
{
    Guid? UserId { get; }        // Giriş yapılmadıysa boş
    Guid? CompanyId { get; }     // Uygulama sahibinde ve giriş yapılmadıysa boş
    bool IsAuthenticated { get; }
    bool IsInRole(string role);  // Kullanım: currentUser.IsInRole(RoleNames.HumanResources)
}