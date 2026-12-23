using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Features.Auth.Commands;
using MediatR;

namespace ATRIA.API.Endpoints.Auth;

// Giriş ve hesap işlemleri. Giriş endpoint'i token OLMADAN çağrılır (henüz token yok, onu almaya geliyoruz).
// Bir sonraki adımda bütün API'yi korumalı yapacağız; o zaman buraya AllowAnonymous ekleyeceğiz.
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        // POST /api/auth/login
        // AllowAnonymous: token OLMADAN çağrılabilir (zaten token'ı almaya geliyoruz).
        // Varsayılan kural "her şey korumalı" olduğu için bunu bilerek açıyoruz.
        auth.MapPost("/login", async (LoginCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
               .AllowAnonymous()
               .RequireRateLimiting(RateLimitPolicies.Login)
        .RequireTurnstile();   // Bot doğrulaması: X-Turnstile-Token başlığı (işlem kaydı 5b)



        // POST /api/auth/login/verify → { loginTicket, code, trustDevice } → LoginResult (token'lar, istenirse trustedDeviceToken)
        // NE YAPAR: Girişin 2. adımı. Bilet geçersizse 401, kod yanlışsa 400.
        // KİM: Herkes (token yok; kimlik biletten). ANGULAR: "Doğrulama kodunu girin" ekranı.
        auth.MapPost("/login/verify", async (VerifyLoginCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);



        // POST /api/auth/login/backup-code → { loginTicket, code: "ABCD-2345", trustDevice } → LoginResult (token'lar)
        // NE YAPAR: SMS kodu yerine yedek kodla girer. 5 yanlışta bilet geçersiz (401, şifre yeniden istenir).
        // KİM: Uygulama sahibi (token yok; kimlik biletten). ANGULAR: "Yedek kodunuzu girin" ekranı.
        auth.MapPost("/login/backup-code", async (LoginWithBackupCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);


        // POST /api/auth/login/send-code → { loginTicket, channel: "Sms" | "Email" }
        // NE YAPAR: Yeni kod gönderir; diğer kanaldaki kod geçersiz olur. İlk girişte Email kapalı (400).
        // KİM: Herkes (token yok; kimlik biletten). ANGULAR: "Tekrar gönder" ve "Kodu e-postayla gönder".
        auth.MapPost("/login/send-code", async (SendLoginCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);




        // POST /api/auth/kvkk-consent → KVKK onayı
        // FirstLoginSetup: ilk girişi bitmemiş (sınırlı) token da kabul edilir.
        auth.MapPost("/kvkk-consent", async (IMediator mediator) =>
        {
            var response = await mediator.Send(new AcceptKvkkCommand());
            return response.ToHttpResult();
        })
        .RequireAuthorization(Policies.FirstLoginSetup);

        // POST /api/auth/initial-password → ilk girişte geçici şifreyi değiştir
        auth.MapPost("/initial-password", async (SetInitialPasswordCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
                .RequireAuthorization(Policies.FirstLoginSetup)
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // POST /api/auth/refresh → yeni access token
        // AllowAnonymous: access token'ın süresi dolmuş olabilir; kimliği refresh token'dan buluyoruz.
        auth.MapPost("/refresh", async (RefreshTokenCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
                .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // POST /api/auth/logout → refresh token'ı iptal et
        auth.MapPost("/logout", async (LogoutCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous();




        // ---------- ŞİFREMİ UNUTTUM (Profilim P4) ----------
        // Üçü de token OLMADAN çağrılır. Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".

        // POST /api/auth/password-reset/request → { companyCode, loginName }
        // Hesap olsun olmasın HEP aynı cevap ve en az 1,5 saniye (hesabın varlığı belli edilmez).
        auth.MapPost("/password-reset/request", async (RequestPasswordResetCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.VerificationCode)
        .RequireTurnstile();   // Bot doğrulaması: SMS gönderen uç, botlar SMS harcatmasın (işlem kaydı 5b)

        // POST /api/auth/password-reset/verify → { companyCode, loginName, code } → { resetToken, expiresAt } (10 dakika)
        auth.MapPost("/password-reset/verify", async (VerifyPasswordResetCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // POST /api/auth/password-reset/complete → { resetToken, newPassword, confirmPassword }
        auth.MapPost("/password-reset/complete", async (CompletePasswordResetCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);



        // ---------- BU İŞLEMİ BEN YAPMADIM (Profilim P8) ----------
        // Güvenlik e-postasındaki bağlantı Angular'ın sayfasını açar (/secure-account?token=...); sayfa bileti gövdeyle gönderir.
        // Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".

        // POST /api/auth/secure-account/preview → { token } → { eventTitle, occurredAt, deviceText, ipAddressText, personName, companyName, expiresAt }
        // Sayfa açılınca. Bileti HARCAMAZ (e-posta tarayıcıları bağlantıları açar).
        auth.MapPost("/secure-account/preview", async (PreviewSecureAccountCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // POST /api/auth/secure-account/confirm → { token } → { reportNumber, securedAt, isManager }
        // "Hesabımı güvenliğe al": bütün oturumlar kapanır, giriş ve Şifremi unuttum hesap açılana kadar kapalı. Hesabı İK açar; müdürünkini uygulama sahibi.
        auth.MapPost("/secure-account/confirm", async (ConfirmSecureAccountCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
               .RequireRateLimiting(RateLimitPolicies.Auth)
        .RequireTurnstile();   // Bot doğrulaması: hesabı kilitleyen uç (işlem kaydı 5b)

        // POST /api/auth/secure-account/dismiss → { token }
        // "Bu işlemi ben yaptım": bağlantı geçersiz olur, başka bir şey yapılmaz.
        auth.MapPost("/secure-account/dismiss", async (DismissSecureAccountCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth);


    }
}