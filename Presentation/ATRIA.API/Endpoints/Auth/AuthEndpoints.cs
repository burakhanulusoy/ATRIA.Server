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
        .RequireRateLimiting(RateLimitPolicies.Login);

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

    }
}