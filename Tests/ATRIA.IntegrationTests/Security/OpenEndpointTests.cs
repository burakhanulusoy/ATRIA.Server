using ATRIA.IntegrationTests.Setup;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.IntegrationTests.Security;

// Giriş yapmadan açılan adresler. Yeni bir adres yanlışlıkla herkese açılırsa bu test kalır.
public class OpenEndpointTests(AtriaFixture atria)
{
    // Bir adresi BİLEREK herkese açıyorsan buraya ekle
    private static readonly string[] OpenPaths =
    [
        "/api/auth/login",
        "/api/auth/login/backup-code",
        "/api/auth/login/send-code",
        "/api/auth/login/verify",
        "/api/auth/logout",
        "/api/auth/password-reset/complete",
        "/api/auth/password-reset/request",
        "/api/auth/password-reset/verify",
        "/api/auth/refresh",
        "/api/auth/secure-account/confirm",
        "/api/auth/secure-account/dismiss",
        "/api/auth/secure-account/preview",
        "/api/meetings/livekit-webhook",    // Kapıyı LiveKit'in imzası tutar
        "/api/support/guest-tickets",       // Giriş yapamayanın destek talebi
        "/hangfire",                        // Kapıyı uygulama sahibinin çerezi tutar
        "/hangfire-login",
        "/health/live"
    ];

    [Fact]
    public void OnlyKnownPaths_AreOpenToEveryone()
    {
        IEnumerable<string> open = GetEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(GetPath)
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(OpenPaths.Order(StringComparer.Ordinal), open);
    }

    [Fact]
    public void DevelopmentTools_DoNotExistOutsideDevelopment()
    {
        // Örnek veri üretme, deneme harcaması ve API tarifi sadece geliştirmede
        string[] developmentPaths = ["/api/dev", "/openapi", "/scalar"];

        Assert.DoesNotContain(GetEndpoints().Select(GetPath), path => developmentPaths.Any(path.StartsWith));
    }

    private IEnumerable<RouteEndpoint> GetEndpoints()
    {
        return atria.Api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
    }

    // "/hangfire/{**path}" → "/hangfire"
    private static string GetPath(RouteEndpoint endpoint)
    {
        string path = endpoint.RoutePattern.RawText ?? string.Empty;
        return "/" + path.Trim('/').Split("/{")[0];
    }
}