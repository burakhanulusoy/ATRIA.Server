using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Admin;

// UYGULAMA SAHİBİ: /api/admin. Hangfire panelinin girişi, şirket kurma (O1) ve şirketler ekranı (O2).
// Kararlar: proje notları, "Temizlik adımı kararları", "Uygulama sahibi O1 kararları" ve "Uygulama sahibi O2 kararları" (19 Aralık 2026).
// Şirketlerin içeriğine (mesaj, toplantı, belge, rapor) giden bir uç burada YOK: uygulama sahibi onları göremez.
public static class AdminEndpoints
{
    private const string InvalidTicketMessage = "Bağlantı geçersiz ya da süresi dolmuş. Paneli Atria'dan yeniden açın.";

    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder admin = app.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(Policies.AppOwner);


        // POST /api/admin/companies
        // NE YAPAR: Yeni şirketi kurar: departmanlar ve kanalları, genel kanal, resmî tatiller, müdür hesabı (geçici şifre)
        //           ve müdüre "Atria hesabınız hazır" e-postası. Hepsi tek işlemde; e-posta gidemezse hiçbiri kaydedilmez.
        // CEVAP: { companyId, companyCode, managerLoginName, managerEmail, plan, subscriptionEndDate, departmentCount, holidayYears }
        admin.MapPost("/companies", async (CreateCompanyCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/companies/preview?name=&managerFirstName=&managerLastName=
        // NE YAPAR: "Sistemin oluşturacakları" kartı: şirket kodu örneği ve müdürün kullanıcı adı. Hiçbir şey kaydetmez.
        admin.MapGet("/companies/preview", async ([AsParameters] PreviewCompanyQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/companies?search=&status=&page=
        // NE YAPAR: Şirketler listesi (20'li sayfa) ve üstteki kartlar. status: All, Active, Trial, Expiring, Suspended, Setup.
        admin.MapGet("/companies", async ([AsParameters] GetCompaniesQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/companies/{id}
        // NE YAPAR: Düzenleme, abonelik ve askıya alma pencereleri için şirketin kurulum ve abonelik bilgileri, müdürü.
        admin.MapGet("/companies/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyDetailQuery(id), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/admin/companies/{id}   gövde: { name, sector, taxOffice, taxNumber, phone, email, address }
        // NE YAPAR: Şirket kimliğini değiştirir. Kod değişmez. Id adresten alınır, gövdedeki yok sayılır.
        admin.MapPut("/companies/{id:guid}", async (Guid id, UpdateCompanyIdentityCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { Id = id }, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/admin/companies/{id}/subscription   gövde: { plan, userLimit, subscriptionEndDate }
        // NE YAPAR: Paket, kişi sınırı, bitiş. Süresi dolduğu için askıdaki şirket ileri tarihli bitişle açılır.
        admin.MapPut("/companies/{id:guid}/subscription", async (Guid id, UpdateSubscriptionCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { Id = id }, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/companies/{id}/suspend   gövde: { reason, note }
        // NE YAPAR: Askıya alır: giriş kapanır, açık oturumlar en geç 1 dakikada düşer, veri silinmez, müdürlere e-posta.
        admin.MapPost("/companies/{id:guid}/suspend", async (Guid id, SuspendCompanyCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { Id = id }, cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/companies/{id}/reactivate   (gövde yok)
        // NE YAPAR: Askıdan çıkarır: müdür ilk girişini tamamladıysa Aktif, yoksa Kurulumda.
        admin.MapPost("/companies/{id:guid}/reactivate", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ReactivateCompanyCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/companies/{id}/resend-manager-credentials   gövde isteğe bağlı: { managerEmail }
        // NE YAPAR: Şirket Kurulumda iken müdüre yeni geçici şifre; e-posta yanlış yazıldıysa düzeltir.
        admin.MapPost("/companies/{id:guid}/resend-manager-credentials", async (Guid id, ResendManagerCredentialsCommand? command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResendManagerCredentialsCommand(id, command?.ManagerEmail), cancellationToken);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);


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