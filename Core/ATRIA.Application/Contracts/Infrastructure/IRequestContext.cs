
using System.Net;

namespace ATRIA.Application.Contracts.Infrastructure;

// İsteğin nereden geldiği: IP adresi ve kısa cihaz bilgisi (işlem kaydı için).
// ICurrentUserService "kim?" sorusunu, bu "nereden?" sorusunu cevaplar. İkisi de HTTP'yi Application'dan saklar.
// HTTP isteği yoksa (Hangfire işi) ikisi de boş döner.
public interface IRequestContext
{
    IPAddress? IpAddress { get; }   // Proxy arkasındaysa X-Forwarded-For'dan gelen gerçek adres (Program.cs: UseForwardedHeaders)
    string? TrustedDeviceToken { get; }   // Güvenilen cihazın anahtarı ("X-Trusted-Device" başlığı, iki adımlı giriş); yoksa null
    string? Device { get; }         // "Chrome · Windows", "Postman", "Betik (curl)"; ham user-agent saklanmaz
}