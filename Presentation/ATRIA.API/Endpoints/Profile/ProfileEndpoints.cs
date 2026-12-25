using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Queries;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Profile;

// Profilim: giriş yapmış herkesin kendi hesabı (uygulama sahibi de). Kural yazılmadı: varsayılan kural
// (giriş yapmış ve ilk girişini tamamlamış) geçerli. Kararlar: proje notları, "Profilim P5 kararları", "Profilim P6 kararları",
// "Profilim P7 kararları" ve "Profilim P9 kararları".
public static class ProfileEndpoints
{
    public static void MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder profile = app.MapGroup("/api/profile").WithTags("Profile");


        // ---------- PROFİLİM SAYFASI (P9) ----------

        // GET /api/profile
        // NE YAPAR: Profilim sayfasının tamamı: üst kart, hesap güvenliği (24 saat kuralı dahil), kişisel ve iş bilgileri,
        //           özlük dosyası, bildirim ayarları, KVKK onayı, son 7 günde İK değişikliği bandı.
        profile.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyProfileQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/profile/photo   form-data, alan adı "file" (JPG ya da PNG)
        // NE YAPAR: Kendi fotoğrafını yükler ya da değiştirir. Kişinin kendi fotoğrafı işlem kaydına girmez.
        profile.MapPut("/photo", async (IFormFile file, ICurrentUserService currentUser, IMediator mediator, CancellationToken cancellationToken) =>
        {
            await using Stream content = file.OpenReadStream();

            var command = new UploadProfilePhotoCommand(currentUser.UserId!.Value, content, file.ContentType, file.Length);
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        })
        // JWT Authorization başlığında: çerezli sitelere karşı olan CSRF koruması burada gerekmez (Kişiler'deki uçla aynı)
        .DisableAntiforgery();

        // DELETE /api/profile/photo
        // NE YAPAR: Kendi fotoğrafını kaldırır (Angular baş harfleri gösterir).
        profile.MapDelete("/photo", async (ICurrentUserService currentUser, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveProfilePhotoCommand(currentUser.UserId!.Value), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/profile/documents/{documentId}/link
        // NE YAPAR: Özlük dosyamdaki bir belgeyi açar (kısa süreli imzalı bağlantı). Kendi belgesi işlem kaydına girmez.
        profile.MapGet("/documents/{documentId:guid}/link", async (Guid documentId, ICurrentUserService currentUser, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetEmployeeDocumentLinkQuery(currentUser.UserId!.Value, documentId), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/profile/notifications   gövde: { "messageSoundEnabled": true, "meetingAlertsEnabled": true, "muteDuringMeetings": true, "desktopNotificationsEnabled": false, "notificationSoundEnabled": true }
        // NE YAPAR: Bildirim ayarlarını kaydeder (beşi birlikte). Backend sadece saklar, uygulayan Angular'dır.
        // ANGULAR: "Bildirim sesi" (notificationSoundEnabled) zilin sesidir: "Toplantıdayken sessiz" onu da susturur, Meşgulken hiç çalmaz.
        profile.MapPut("/notifications", async (UpdateNotificationSettingsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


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

        // ---------- GÜVENİLEN CİHAZLAR (iki adımlı giriş) ----------
        // Kişi sadece kendi cihazlarını görür ve kaldırır. Kaldırmak oturumu kapatmaz; sonraki girişte kod sorulur.

        // GET /api/profile/trusted-devices   (varsa X-Trusted-Device başlığı: "Bu cihaz" etiketi için)
        // CEVAP: [{ id, deviceName, isCurrent, trustedAt, lastUsedAt, expiresAt }]
        // KİM: Giriş yapmış herkes. ANGULAR: Profilim > Güvenilen cihazlar.
        profile.MapGet("/trusted-devices", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetTrustedDevicesQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/profile/trusted-devices/{id}
        // NE YAPAR: Tek cihazın güvenini siler. Başkasının cihazı 404. KİM: Giriş yapmış herkes. ANGULAR: "Kaldır".
        profile.MapDelete("/trusted-devices/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveTrustedDeviceCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/profile/trusted-devices
        // NE YAPAR: Bu cihaz dahil hepsinin güvenini siler; cevap kaldırılan sayı. KİM: Giriş yapmış herkes. ANGULAR: "Hepsini kaldır".
        profile.MapDelete("/trusted-devices", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveAllTrustedDevicesCommand(), cancellationToken);
            return response.ToHttpResult();
        });

        // ---------- YEDEK KODLAR (iki adımlı giriş) ----------
        // KİM: Beşi de sadece uygulama sahibi (diğerleri 403).
        RouteGroupBuilder backupCodes = profile.MapGroup("/backup-codes").RequireAuthorization(Policies.AppOwner);

        // GET /api/profile/backup-codes → { total, remaining, requiresSetup, isLow }
        // ANGULAR: Hesap ayarlarındaki "Yedek kodlar" kartı.
        backupCodes.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetBackupCodeStatusQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/profile/backup-codes   (gövde yok) → { batchId, codes }
        // NE YAPAR: İLK 10 kod. Kodlar /confirm çağrılana kadar geçersiz. Zaten kod varsa 409.
        // ANGULAR: "Yedek kodlarınızı kaydedin" ekranı açılınca.
        backupCodes.MapPost("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CreateBackupCodesCommand(), cancellationToken);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // POST /api/profile/backup-codes/confirm   gövde: { "batchId": "..." }
        // NE YAPAR: Ekrandaki kodlar geçerli olur, eski kodlar iptal. ANGULAR: "Kaydettim" kutusu ve devam düğmesi.
        backupCodes.MapPost("/confirm", async (ConfirmBackupCodesCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        });

        // POST /api/profile/backup-codes/request-code   gövde: { "currentPassword": "..." }
        // NE YAPAR: Yenilemenin 1. adımı; şifre doğruysa telefona kod gider. ANGULAR: "Yedek kodları yenile" penceresi.
        backupCodes.MapPost("/request-code", async (RequestBackupCodeRenewalCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);

        // POST /api/profile/backup-codes/renew   gövde: { "code": "482913" } → { batchId, codes }
        // NE YAPAR: Yenilemenin 2. adımı; 10 yeni kod döner. Eski kodlar /confirm çağrılana kadar çalışır.
        backupCodes.MapPost("/renew", async (RenewBackupCodesCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.Auth);

        // ---------- TELEFONU DEĞİŞTİR (Profilim P7) ----------
        // Onaylı tasarımdaki 3 adım: şifre ve numara → e-posta kodu → numarayı onayla.
        // Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".

        // DELETE /api/profile/phone/pending
        // NE YAPAR: İK'nın yazdığı ve 24 saat bekleyen yeni numarayı iptal eder; şu anki numara kalır. Bekleyen yoksa 404.
        // KİM: Numarası beklemede olan müdür. ANGULAR: Profilim'de "Telefonunuz ... tarihinde değişecek" bandındaki "İptal et".
        profile.MapDelete("/phone/pending", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CancelPendingPhoneChangeCommand(), cancellationToken);
            return response.ToHttpResult();
        });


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