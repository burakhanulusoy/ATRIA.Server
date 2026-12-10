namespace ATRIA.Application.Features.Auth.Results;

// Başarılı girişte Angular'a dönen bilgiler.
public class LoginResult
{
    public string AccessToken { get; set; } = string.Empty;   // Angular her istekte bunu gönderecek
    public DateTime ExpiresAt { get; set; }                   // Token'ın bitiş zamanı (UTC)

    // Ekranın üst köşesinde görünen bilgiler (her seferinde ayrıca istek atmamak için)
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string? CompanyName { get; set; }                  // Uygulama sahibinde boş
    public List<string> Roles { get; set; } = new List<string>();

    // Angular bunlara bakıp kullanıcıyı doğru ekrana yönlendirir:
    public bool RequiresPasswordChange { get; set; }   // true → "Yeni şifre belirleme" ekranı (geçici şifreyle girdi)
    public bool RequiresKvkkConsent { get; set; }      // true → KVKK onay ekranı
}