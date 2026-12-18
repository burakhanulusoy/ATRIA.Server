using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Features.MyProfile.Commands;
using MediatR;

namespace ATRIA.API.Endpoints.Profile;

// Profilim: giriş yapmış herkesin kendi hesabı (uygulama sahibi de). Kural yazılmadı: varsayılan kural
// (giriş yapmış ve ilk girişini tamamlamış) geçerli. Kararlar: proje notları, "Profilim P5 kararları", "Profilim P6 kararları" ve "Profilim P7 kararları".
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


        // ---------- E-POSTAYI DEĞİŞTİR (Profilim P6) ----------
        // Onaylı tasarımdaki 3 adım: şifre ve yeni adres → telefon kodu → yeni adresi onayla.
        // Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".

        // POST /api/profile/email/request-code   gövde: { "currentPassword": "...", "newEmail": "a.yilmaz@abcyazilim.com" }
        // NE YAPAR: 1. adım. 24 saat kuralı, mevcut şifre ve yeni adres uygunsa kayıtlı telefona SMS kodu.
        //           "Kodu tekrar gönder" (SMS) aynı gövdeyle bu ucu yeniden çağırır.
        // CEVAP: { maskedDestination (telefon), expiresAt, resendAvailableAt }
        profile.MapPost("/email/request-code", async (RequestEmailChangeCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/email/verify-phone   gövde: { "code": "482913", "newEmail": "a.yilmaz@abcyazilim.com" }
        // NE YAPAR: 2. adım. Telefon kodu doğruysa YENİ adrese e-posta kodu gönderir.
        // CEVAP: { maskedDestination (yeni adres), expiresAt, resendAvailableAt }
        profile.MapPost("/email/verify-phone", async (VerifyEmailChangePhoneCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/email/resend-email-code   gövde: { "newEmail": "a.yilmaz@abcyazilim.com" }
        // NE YAPAR: 3. adımda "Kodu tekrar gönder". Sadece o adrese açık bir kod varsa (telefon kodu doğrulandıysa).
        profile.MapPost("/email/resend-email-code", async (ResendEmailChangeCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/email/confirm   gövde: { "code": "731045", "newEmail": "a.yilmaz@abcyazilim.com" }
        // NE YAPAR: 3. adım. Yeni adrese gelen kod doğruysa adres değişir; eski adrese bilgi e-postası gider.
        //           Oturumlar kapanmaz; telefon 24 saat değiştirilemez.
        profile.MapPost("/email/confirm", async (ConfirmEmailChangeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);


        // ---------- TELEFONU DEĞİŞTİR (Profilim P7) ----------
        // Onaylı tasarımdaki 3 adım: şifre ve numara → e-posta kodu → numarayı onayla.
        // Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".

        // POST /api/profile/phone/request-code   gövde: { "currentPassword": "...", "newPhoneNumber": "+905331234560" }
        // NE YAPAR: 1. adım. 24 saat kuralı, mevcut şifre ve yeni numara uygunsa kayıtlı e-postaya kod.
        //           "Kodu tekrar gönder" (e-posta) aynı gövdeyle bu ucu yeniden çağırır.
        // CEVAP: { maskedDestination (e-posta), expiresAt, resendAvailableAt }
        profile.MapPost("/phone/request-code", async (RequestPhoneChangeCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/phone/verify-email   gövde: { "code": "482913", "newPhoneNumber": "+905331234560" }
        // NE YAPAR: 2. adım. E-posta kodu doğruysa YENİ numaraya SMS kodu gönderir.
        // CEVAP: { maskedDestination (yeni numara), expiresAt, resendAvailableAt }
        profile.MapPost("/phone/verify-email", async (VerifyPhoneChangeEmailCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/phone/resend-sms-code   gövde: { "newPhoneNumber": "+905331234560" }
        // NE YAPAR: 3. adımda "Kodu tekrar gönder". Sadece o numaraya açık bir kod varsa (e-posta kodu doğrulandıysa).
        profile.MapPost("/phone/resend-sms-code", async (ResendPhoneChangeCodeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/phone/confirm   gövde: { "code": "731045", "newPhoneNumber": "+905331234560" }
        // NE YAPAR: 3. adım. Yeni numaraya gelen kod doğruysa numara değişir; kayıtlı adrese bilgi e-postası gider.
        //           Oturumlar kapanmaz; e-posta 24 saat değiştirilemez.
        profile.MapPost("/phone/confirm", async (ConfirmPhoneChangeCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);
    }
}