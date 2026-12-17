using System.Net;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// IP adresinin e-postada ve ekranda görünen hali. Veritabanında adres olduğu gibi kalır.
public static class IpAddressDisplay
{
    private const string Unknown = "Bilinmiyor";
    private const string Local = "Yerel bilgisayar (geliştirme)";

    // Boşsa "Bilinmiyor"; bu bilgisayarın kendisiyse (::1, 127.0.0.1) "Yerel bilgisayar (geliştirme)"; değilse adresin kendisi.
    public static string Format(IPAddress? ipAddress)
    {
        if (ipAddress is null)
        {
            return Unknown;
        }

        if (IPAddress.IsLoopback(ipAddress))
        {
            return Local;
        }

        return ipAddress.ToString();
    }
}