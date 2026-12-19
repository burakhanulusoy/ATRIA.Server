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

    private static bool IsLocalRequest(HttpContext httpContext)
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress;
        return remoteIp is not null && System.Net.IPAddress.IsLoopback(remoteIp);
    }
}