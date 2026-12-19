using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.API.Endpoints.Admin;

// UYGULAMA SAHİBİ: /api/admin. Şimdilik sadece Hangfire panelinin girişi; şirket kurma (sonraki adım) da buraya gelecek.
// Kararlar: proje notları, "Temizlik adımı kararları (19 Aralık 2026)".
public static class AdminEndpoints
{
    private const string InvalidTicketMessage = "Bağlantı geçersiz ya da süresi dolmuş. Paneli Atria'dan yeniden açın.";

    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder admin = app.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(Policies.AppOwner);


        // POST /api/admin/hangfire-session   (gövde yok)
        // NE YAPAR: Hangfire paneli için 60 saniyelik, tek kullanımlık bir giriş bileti verir.
        // CEVAP: { url: "/hangfire-login?ticket=...", expiresAt }. Angular bu adresi (API'nin adresiyle) yeni sekmede açar.
        admin.MapPost("/hangfire-session", (ICurrentUserService currentUser, HangfireDashboardSessions sessions) =>
        {
            string ticket = sessions.CreateTicket(currentUser.UserId!.Value);
            var session = new HangfireSessionResult(
                $"{HangfireDashboardSessions.LoginPath}?ticket={Uri.EscapeDataString(ticket)}",
                DateTime.UtcNow + HangfireDashboardSessions.TicketLifetime);

            return BaseResult<HangfireSessionResult>.Success(session).ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);


        // GET /hangfire-login?ticket=...   (giriş gerektirmez; bilet kanıttır)
        // NE YAPAR: Bilet doğruysa 30 dakikalık panel çerezini yazar ve /hangfire'a yönlendirir.
        // Çerez: HttpOnly (JavaScript okuyamaz), Secure (sadece https), SameSite=Lax (başka siteden gelen POST'ta gitmez;
        //        Angular'dan açılan sekmede ilk yönlendirmede de gitsin diye Strict değil), Path=/hangfire (sadece panele gider).
        app.MapGet(HangfireDashboardSessions.LoginPath, (string? ticket, HttpContext httpContext, HangfireDashboardSessions sessions) =>
        {
            if (!sessions.TryRedeemTicket(ticket, out string sessionValue))
            {
                return BaseResult<bool>.Unauthorized(InvalidTicketMessage).ToHttpResult();
            }

            httpContext.Response.Cookies.Append(HangfireDashboardSessions.CookieName, sessionValue, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = HangfireDashboardSessions.DashboardPath,
                MaxAge = HangfireDashboardSessions.SessionLifetime
            });

            return Results.Redirect(HangfireDashboardSessions.DashboardPath);
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth)
        .ExcludeFromDescription();
    }
}

// Panel girişinin bileti: açılacak adres (API'nin kökünden) ve son kullanma anı (UTC)
public record HangfireSessionResult(string Url, DateTime ExpiresAt);