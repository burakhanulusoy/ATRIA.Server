using ATRIA.API.Extensions;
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
        auth.MapPost("/login", async (LoginCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();   // başarılı 200, hatalı şifre 401, kapalı hesap 403
        });
    }
}