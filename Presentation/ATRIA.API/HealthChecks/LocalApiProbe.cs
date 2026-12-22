using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net;

namespace ATRIA.API.HealthChecks;

// Uygulamanın KENDİ adresine gerçek bir HTTP isteği gönderir (API ve SignalR kontrolleri).
// Adres ayar dosyasından değil Kestrel'in dinlediği adreslerden okunur; geliştirmede http://localhost:5125.
public class LocalApiProbe(IServer server, IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "self-health";

    public async Task<HttpStatusCode> SendAsync(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(GetBaseAddress(), path));

        HttpClient client = httpClientFactory.CreateClient(HttpClientName);
        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        return response.StatusCode;
    }

    private Uri GetBaseAddress()
    {
        ICollection<string> addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];

        // Önce http: geliştirme sertifikasıyla uğraşılmaz
        string address = addresses.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            ?? addresses.FirstOrDefault()
            ?? throw new InvalidOperationException("API'nin dinlediği adres bulunamadı.");

        // "Bütün ağ kartlarını dinle" yazımları istek adresi olarak kullanılamaz
        foreach (string wildcard in new[] { "://+", "://*", "://[::]", "://0.0.0.0" })
        {
            address = address.Replace(wildcard, "://localhost", StringComparison.Ordinal);
        }

        return new Uri(address);
    }
}