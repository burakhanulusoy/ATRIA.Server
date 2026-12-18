using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Features.MyProfile.Commands;
using MediatR;

namespace ATRIA.API.Endpoints.Profile;

// Profilim: giriş yapmış herkesin kendi hesabı (uygulama sahibi de). Kural yazılmadı: varsayılan kural
// (giriş yapmış ve ilk girişini tamamlamış) geçerli. Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public static class ProfileEndpoints
{
    public static void MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder profile = app.MapGroup("/api/profile").WithTags("Profile");


        // POST /api/profile/password/request-code   gövde: { "currentPassword": "..." }
        // NE YAPAR: Şifreyi değiştir penceresi, 1. adım. Mevcut şifre doğruysa kayıtlı telefona 6 haneli kod gönderir.
        //           Yanlış mevcut şifre hatalı giriş gibi sayılır (5'te 15 dakika kilit).
        // CEVAP: { maskedPhone, expiresAt, resendAvailableAt }
        profile.MapPost("/password/request-code", async (RequestPasswordChangeCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);


        // POST /api/profile/password/change   gövde: { "code": "482913", "newPassword": "...", "confirmPassword": "...", "refreshToken": "..." }
        // NE YAPAR: 2. adım. Kod doğruysa şifreyi değiştirir; diğer cihazlardaki oturumlar kapanır.
        // CEVAP: bu cihaz için YENİ token çifti (giriş cevabıyla aynı); Angular eskisini bununla değiştirir.
        profile.MapPost("/password/change", async (ChangePasswordCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);
    }
}