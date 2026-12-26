using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.API.Security;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Reports.Jobs;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev. Canlıda bu uçlar hiç tanımlanmaz (EndpointRegistrations ortamı kontrol eder).
// Kararlar: proje notları, "Örnek veri kararları (16 Aralık 2026)", "Profilim P2 kararları", "Profilim P3 kararları" ve "Profilim P8 kararları (18 Aralık 2026)".
public static class DevEndpoints
{
    public static void MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder dev = app.MapGroup("/api/dev")
            .WithTags("Dev")
            .RequireAuthorization(Policies.CompanyUser);

        // POST /api/dev/error-test
        // NE YAPAR: Bilerek beklenmeyen hata fırlatır; 500 cevabındaki hata kodunu ve Seq kaydını denemek için.
        // KİM: Şirketteki herhangi biri.
        dev.MapPost("/error-test", IResult () =>
        {
            throw new InvalidOperationException("Deneme hatası (POST /api/dev/error-test).");
        });




        // POST /api/dev/slow-query   (gövde yok)
        // NE YAPAR: Veritabanını bilerek 1 saniye bekletir; Seq'e düşen "Yavaş sorgu" kaydını denemek için. Veriye dokunmaz.
        //           AppDbContext'i doğrudan kullanan tek uç: denenen şey EF Core'un kendisi, araya servis koymaya değmez.
        // KİM: Şirketteki herhangi biri.
        dev.MapPost("/slow-query", async (AppDbContext context, CancellationToken cancellationToken) =>
        {
            double seconds = 1;
            await context.Database.ExecuteSqlAsync($"SELECT pg_sleep({seconds})", cancellationToken);
            return BaseResult<string>.Success("Yavaş sorgu çalıştı. Seq'te \"Yavaş sorgu\" diye ara.").ToHttpResult();
        });




        // POST /api/dev/demo-activity
        // NE YAPAR: Örnek veriyi baştan üretir (önce eskisini siler): 10 örnek çalışan ("demo." kullanıcı adları, seed şifresi),
        //           son 30 günün (dünden geriye) aktiflik kayıtları (örnek ve gerçek kişiler), örnek kişilere toplantı,
        //           görüşme, izin ve görev. Ardından gece özet işini çalıştırır; raporlar hemen dolu gelir. Bugüne dokunmaz.
        // KİM: Müdür. Birkaç saniye sürebilir.
        dev.MapPost("/demo-activity", async (
            ICurrentUserService currentUser,
            IDemoDataService demoData,
            ActivitySummaryJob summaryJob,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<DemoDataResult>.Forbidden("Örnek veriyi sadece müdür üretebilir.").ToHttpResult();
            }

            string? password = configuration["DevSeed:Password"];
            if (string.IsNullOrEmpty(password))
            {
                return BaseResult<DemoDataResult>.Fail("Secrets.json'da 'DevSeed:Password' bulunamadı.").ToHttpResult();
            }

            DemoDataResult result = await demoData.GenerateAsync(currentUser.CompanyId!.Value, password, cancellationToken);
            await summaryJob.RunAsync(cancellationToken);

            return BaseResult<DemoDataResult>.Success(result).ToHttpResult();
        });


        // DELETE /api/dev/demo-activity
        // NE YAPAR: Örnek kişileri ve onlara ait her şeyi, gerçek kişilere eklenen örnek aktifliği siler; özetleri yeniden çıkarır.
        // KİM: Müdür.
        dev.MapDelete("/demo-activity", async (
            ICurrentUserService currentUser,
            IDemoDataService demoData,
            ActivitySummaryJob summaryJob,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<DemoDataResult>.Forbidden("Örnek veriyi sadece müdür silebilir.").ToHttpResult();
            }

            DemoDataResult result = await demoData.RemoveAsync(currentUser.CompanyId!.Value, cancellationToken);
            await summaryJob.RunAsync(cancellationToken);

            return BaseResult<DemoDataResult>.Success(result).ToHttpResult();
        });


        // POST /api/dev/sms-test
        // NE YAPAR: Giriş yapan kişinin KENDİ kayıtlı cep telefonuna doğrulama kodu gönderir (gövde yok, başka numara verilemez).
        //           Sms:Provider "Log" ise kod sadece log'a yazılır; "TurkeySms" ise gerçek SMS gider ve 1 kredi harcanır.
        //           Cevaptaki code, telefona gelenle karşılaştırmak için (sadece bu geliştirme ucunda döner).
        // KİM: Şirketteki herkes.
        dev.MapPost("/sms-test", async (
            ICurrentUserService currentUser,
            UserManager<AppUser> userManager,
            IVerificationCodeSender codeSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
            if (user is null || string.IsNullOrWhiteSpace(user.PhoneNumber))
            {
                return BaseResult<SmsTestResult>.Fail("Hesabında kayıtlı cep telefonu yok.").ToHttpResult();
            }

            VerificationCodeSendResult sent = await codeSender.SendAsync(user.PhoneNumber, cancellationToken);

            var result = new SmsTestResult(
                Provider: configuration["Sms:Provider"] ?? string.Empty,
                MaskedPhone: ContactMask.Phone(user.PhoneNumber),
                Succeeded: sent.Succeeded,
                Code: sent.Code,
                FailureReason: sent.FailureReason);

            return BaseResult<SmsTestResult>.Success(result).ToHttpResult();
        });


        // POST /api/dev/verification-code/send   gövde: { "purpose": "PasswordChange" }
        // NE YAPAR: Kod altyapısını (P3) P4'ten önce denemek için: giriş yapan kişinin KENDİ numarasına o amaçla kod gönderir
        //           (e-posta amaçlarında kendi kayıtlı adresine).
        //           60 saniye, saatte 5 / günde 10 sınırları ve IP başına dakikada 5 istek kuralı burada da işler.
        //           Sms:Provider "Log" ise kod konsolda; cevapta kod DÖNMEZ (gerçek akıştaki gibi).
        // KİM: Şirketteki herkes.
        dev.MapPost("/verification-code/send", async (
            DevVerificationCodeRequest request,
            ICurrentUserService currentUser,
            UserManager<AppUser> userManager,
            VerificationCodeService codeService,
            CancellationToken cancellationToken) =>
        {
            AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
            if (user is null || string.IsNullOrWhiteSpace(user.PhoneNumber))
            {
                return BaseResult<CodeSendResult>.Fail("Hesabında kayıtlı cep telefonu yok.").ToHttpResult();
            }

            // E-posta amaçları (P6 yeni adres, P7 telefon değişikliği) kişinin kayıtlı adresine gider
            CodeSendResult result = VerificationRules.ChannelFor(request.Purpose) == VerificationChannel.Email
                ? await codeService.SendEmailAsync(user, request.Purpose, user.Email!, cancellationToken)
                : await codeService.SendSmsAsync(user, request.Purpose, user.PhoneNumber, cancellationToken);


            return BaseResult<CodeSendResult>.Success(result).ToHttpResult();
        })
        .RequireRateLimiting(RateLimitPolicies.VerificationCode);


        // POST /api/dev/verification-code/verify   gövde: { "purpose": "PasswordChange", "code": "482913" }
        // NE YAPAR: Kişinin o amaçtaki son kodunu kendi numarasıyla doğrular (5 hak, 3 dakika, tek kullanımlık).
        // KİM: Şirketteki herkes.
        dev.MapPost("/verification-code/verify", async (
            DevVerificationCodeRequest request,
            ICurrentUserService currentUser,
            UserManager<AppUser> userManager,
            VerificationCodeService codeService,
            CancellationToken cancellationToken) =>
        {
            AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
            if (user is null || string.IsNullOrWhiteSpace(user.PhoneNumber))
            {
                return BaseResult<CodeVerifyResult>.Fail("Hesabında kayıtlı cep telefonu yok.").ToHttpResult();
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return BaseResult<CodeVerifyResult>.Fail("Code", "Kodu yaz.").ToHttpResult();
            }

            string destination = VerificationRules.ChannelFor(request.Purpose) == VerificationChannel.Email ? user.Email! : user.PhoneNumber;
            CodeVerifyResult result = await codeService.VerifyAsync(user, request.Purpose, request.Code, destination, cancellationToken);

            return BaseResult<CodeVerifyResult>.Success(result).ToHttpResult();
        });

        // POST /api/dev/secure-account-link   (gövde yok)
        // NE YAPAR: P8a'yı e-posta düğmeleri (P8b) gelmeden denemek için: giriş yapan kişinin KENDİ hesabı için
        //           "Bu işlemi ben yapmadım" bileti verir ("Şifreniz değiştirildi (deneme)", 7 gün) ve değerini döner.
        //           Bilet /api/auth/secure-account/preview, /confirm ve /dismiss uçlarında kullanılır.
        // KİM: Şirketteki herkes.
        dev.MapPost("/secure-account-link", async (
            ICurrentUserService currentUser,
            UserManager<AppUser> userManager,
            SuspiciousActivityLinks links,
            IUnitOfWork unitOfWork,
            CancellationToken cancellationToken) =>
        {
            AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
            if (user is null)
            {
                return BaseResult<IssuedLink>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.").ToHttpResult();
            }

            IssuedLink link = links.Issue(user, "Şifreniz değiştirildi (deneme)", DateTime.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return BaseResult<IssuedLink>.Success(link).ToHttpResult();
        });

    }
}

// POST /api/dev/sms-test cevabı
public record SmsTestResult(string Provider, string MaskedPhone, bool Succeeded, string? Code, string? FailureReason);

// POST /api/dev/verification-code/send ve /verify gövdesi (send'de Code boş kalır)
public record DevVerificationCodeRequest(VerificationPurpose Purpose, string? Code);