using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Queries;
using ATRIA.Application.Features.SecurityMonitoring.Queries;
using ATRIA.Application.Features.SystemHealth.Commands;
using ATRIA.Application.Features.SystemHealth.Queries;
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


        // POST /api/admin/companies/{id}/resend-manager-credentials   gövde: { managerEmail, managerPhone, identityVerified }
        // NE YAPAR: Müdüre yeni geçici şifre gönderir, e-posta ya da cep telefonunu düzeltir. Müdür hesabını güvenliğe aldıysa
        //           hesabı da açar (İK açamaz). identityVerified yeni kurulan şirket dışında zorunlu, yoksa 400.
        // KİM: Uygulama sahibi. ANGULAR: Şirketler > işlemler menüsü > "Müdür hesabını aç" ve "Giriş bilgilerini yeniden gönder".
        admin.MapPost("/companies/{id:guid}/resend-manager-credentials", async (Guid id, ResendManagerCredentialsCommand? command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResendManagerCredentialsCommand(id, command?.ManagerEmail, command?.ManagerPhone, command?.IdentityVerified ?? false), cancellationToken);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // GET /api/admin/system-health
        // NE YAPAR: Sistem durumu sayfası: genel durum, 11 servis ve 7 günlük geçmişi, arka plan işleri, son olaylar.
        //           Servislere o an BAKMAZ, 5 dakikada bir kaydedilen sonuçları okur.
        // ANGULAR: Zamanlar UTC. i. kutunun başlangıcı = historyStartsAt + i x cellHours saat.
        admin.MapGet("/system-health", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetSystemHealthQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/admin/system-health/check   (gövde yok)
        // NE YAPAR: "Şimdi kontrol et": bütün servislere hemen bakar (en fazla 10 saniye), güncel sayfayı döner.
        //           Son kontrolün üzerinden 1 dakika geçmediyse 409; Angular düğmeyi nextManualCheckAt'e kadar pasif tutar.
        admin.MapPost("/system-health/check", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CheckSystemHealthCommand(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/admin/security?period=   (24h, 7d, 30d; boşsa 7d)
        // NE YAPAR: Güvenlik sayfası: "Dikkat" kartları, 6 olayın sayısı ve önceki dönemle farkı, grafik, şirketler, IP adresleri.
        //           Kişi adı ve kullanıcı adı cevapta YOK (kararı: şirket adı, sayılar ve IP).
        // ANGULAR: 6 olay birden gelir, karta basınca istek atma.
        admin.MapGet("/security", async ([AsParameters] GetSecurityOverviewQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });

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
        app.MapGet(HangfireDashboardSessions.LoginPath, async (string? ticket, HttpContext httpContext, HangfireDashboardSessions sessions) =>
        {
            string? sessionValue = await sessions.RedeemTicketAsync(ticket);
            if (sessionValue is null)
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