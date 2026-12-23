using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.Http;
using System.Net;

namespace ATRIA.Infrastructure.Services.CurrentUser;

// İsteğin IP adresini ve kısa cihaz bilgisini verir (işlem kaydı). HTTP isteği yoksa ikisi de boş.
public class RequestContext(IHttpContextAccessor httpContextAccessor) : IRequestContext
{
    public const string TrustedDeviceHeader = "X-Trusted-Device";
    public IPAddress? IpAddress
    {
        get
        {
            // UseForwardedHeaders proxy'den gelen gerçek adresi buraya zaten yazmış oluyor (Program.cs).
            IPAddress? address = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;

            // Kestrel IPv4 adresini bazen IPv6 kılığında verir ("::ffff:192.0.2.14"); düz IPv4'e çeviriyoruz.
            if (address != null && address.IsIPv4MappedToIPv6)
            {
                return address.MapToIPv4();
            }

            return address;
        }
    }

    // Başlıkta gelir: adres satırına yazılsaydı sunucu günlüklerine düşerdi
    public string? TrustedDeviceToken
    {
        get
        {
            string? token = httpContextAccessor.HttpContext?.Request.Headers[TrustedDeviceHeader].FirstOrDefault();
            return string.IsNullOrWhiteSpace(token) ? null : token;
        }
    }

    public string? Device
    {
        get
        {
            HttpContext? context = httpContextAccessor.HttpContext;
            if (context == null)
            {
                return null;
            }

            return DeviceNameParser.Parse(context.Request.Headers.UserAgent.ToString());
        }
    }
}