using Hangfire.Dashboard;

namespace ATRIA.API.Security;

// Hangfire panelinin kapısı. Geçerli panel çerezi (HangfireDashboardSessions) olan girer.
// Geliştirmede ayrıca bu bilgisayardan gelen istekler çerezsiz de girer (bugünkü davranış).
// Kararlar: proje notları, "Temizlik adımı kararları (19 Aralık 2026)".
public class HangfireDashboardAuthorizationFilter(bool allowLocalRequests) : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        HttpContext httpContext = context.GetHttpContext();

        if (allowLocalRequests && IsLocalRequest(httpContext))
        {
            return true;
        }

        HangfireDashboardSessions sessions = httpContext.RequestServices.GetRequiredService<HangfireDashboardSessions>();
        return sessions.IsValidSession(httpContext.Request.Cookies[HangfireDashboardSessions.CookieName]);
    }

    // Cloudflare Tunnel'dan gelen istek de bağlantı olarak 127.0.0.1'den gelir: o hiçbir zaman "yerel" sayılmaz
    // (yoksa geliştirmede tünel açıkken panel internete çerezsiz açılırdı)
    private static bool IsLocalRequest(HttpContext httpContext)
    {
        if (CloudflareHeaders.IsFromCloudflare(httpContext))
        {
            return false;
        }

        var remoteIp = httpContext.Connection.RemoteIpAddress;
        return remoteIp is not null && System.Net.IPAddress.IsLoopback(remoteIp);
    }
}