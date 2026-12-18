using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Globalization;
using System.Net;

namespace ATRIA.Application.Features.Verification.Services;

// Doğrulama kodu altyapısı: gönderme, sınırlar ve doğrulama. P4-P7'nin handler'ları bunu kullanır.
//
// Kurallar (VerificationRules): 6 hane, 3 dakika, 5 deneme, aynı amaçla 60 saniyede bir, hesap başına saatte 5 ve
// günde 10 SMS; yeni kod eskisini geçersiz kılar; kod amacına ve gittiği numaraya bağlı; HMAC özetiyle saklanır.
// IP başına dakikada 5 istek sınırı burada değil, endpoint'teki rate limiter kuralında (verification-code).
//
// Kayıtlar: hesap sınırı aşılınca security.sms_limit_reached (hesap başına saatte bir), aynı IP'den 10 dakikada
// 3+ hesaba kod istenince auth.sms_pumping_suspected (IP başına 10 dakikada bir), 5 hak bitince auth.verification_failed.
// Kararlar: proje notları, "Profilim P3 kararları (18 Aralık 2026)".
public class VerificationCodeService(
    IVerificationCodeStore codeStore,
    IVerificationCodeSender codeSender,
    VerificationCodeHasher hasher,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    IAuditLogStore auditLogStore,
    IRequestContext requestContext,
    ICurrentUserService currentUser)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // SMS ile kod gönderir. phoneNumber: kodun gideceği numara (+905321234567); P7'de yeni numara, diğerlerinde kayıtlı numara.
    public async Task<CodeSendResult> SendSmsAsync(
        AppUser user, VerificationPurpose purpose, string phoneNumber, CancellationToken cancellationToken)
    {
        if (purpose == VerificationPurpose.PhoneChangeEmail)
        {
            throw new InvalidOperationException("PhoneChangeEmail kodu e-postayla gönderilir, SMS ile değil.");
        }

        DateTime now = DateTime.UtcNow;

        // 1) Aynı amaçla 60 saniye dolmadan yeni kod yok
        DateTime? lastSentAt = await codeStore.GetLastSentAtAsync(user.Id, purpose, cancellationToken);
        if (lastSentAt is not null && now - lastSentAt.Value < VerificationRules.ResendInterval)
        {
            int seconds = (int)Math.Ceiling((VerificationRules.ResendInterval - (now - lastSentAt.Value)).TotalSeconds);
            return new CodeSendResult(CodeSendStatus.TooSoon, RetryAfterSeconds: seconds);
        }

        // 2) Hesabın saatlik ve günlük SMS sınırı (bütün amaçlar)
        int lastHour = await codeStore.CountSentSinceAsync(user.Id, VerificationChannel.Sms, now.AddHours(-1), cancellationToken);
        int lastDay = await codeStore.CountSentSinceAsync(user.Id, VerificationChannel.Sms, now.AddDays(-1), cancellationToken);
        if (lastHour >= VerificationRules.HourlySmsLimit || lastDay >= VerificationRules.DailySmsLimit)
        {
            await RecordLimitReachedAsync(user, lastHour, lastDay, now, cancellationToken);
            return new CodeSendResult(CodeSendStatus.LimitReached);
        }

        // 3) Gönder. Kodu TurkeySMS üretir (geliştirmede LogCodeSender); başarısızsa kayıt açılmaz, sınıra da sayılmaz.
        VerificationCodeSendResult sent = await codeSender.SendAsync(phoneNumber, cancellationToken);
        if (!sent.Succeeded || sent.Code is null)
        {
            return new CodeSendResult(CodeSendStatus.SendFailed);
        }

        // 4) Eski açık kodlar geçersiz, yenisi kaydedilir (kodun kendisi değil özeti)
        await codeStore.InvalidateActiveAsync(user.Id, purpose, now, cancellationToken);

        var code = new VerificationCode
        {
            UserId = user.Id,
            Purpose = purpose,
            Channel = VerificationChannel.Sms,
            DestinationHash = hasher.HashDestination(phoneNumber),
            ExpiresAt = now + VerificationRules.CodeLifetime,
            IpAddress = requestContext.IpAddress
        };
        code.CodeHash = hasher.HashCode(code.Id, purpose, sent.Code);

        codeStore.Add(code);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 5) Aynı IP'den birçok hesaba kod isteniyor mu (SMS kredisini tüketme saldırısı)
        await CheckPumpingAsync(user, now, cancellationToken);

        return new CodeSendResult(CodeSendStatus.Sent, code.ExpiresAt, now + VerificationRules.ResendInterval);
    }

    // Kodu doğrular. destination: kodun gönderildiği numara (P7'de yeni numara); başka bir hedefle kod geçmez.
    public async Task<CodeVerifyResult> VerifyAsync(
        AppUser user, VerificationPurpose purpose, string code, string destination, CancellationToken cancellationToken)
    {
        VerificationCode? active = await codeStore.GetActiveAsync(user.Id, purpose, cancellationToken);
        if (active is null)
        {
            return new CodeVerifyResult(CodeVerifyStatus.NotFound);
        }

        DateTime now = DateTime.UtcNow;
        if (active.ExpiresAt <= now)
        {
            return new CodeVerifyResult(CodeVerifyStatus.Expired);
        }

        bool codeMatches = VerificationCodeHasher.AreEqual(active.CodeHash, hasher.HashCode(active.Id, purpose, code));
        bool destinationMatches = VerificationCodeHasher.AreEqual(active.DestinationHash, hasher.HashDestination(destination));

        if (codeMatches && destinationMatches)
        {
            active.UsedAt = now;   // Tek kullanımlık
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new CodeVerifyResult(CodeVerifyStatus.Verified);
        }

        // Yanlış: hak düşer; 5. yanlışta kod geçersiz olur ve kayda yazılır (aynı SaveChanges'te)
        active.FailedAttempts++;
        int remaining = VerificationRules.MaxAttempts - active.FailedAttempts;

        if (remaining <= 0)
        {
            active.InvalidatedAt = now;
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.VerificationFailed,
                TargetType = AuditTargetType.Person,
                TargetId = user.Id,
                TargetName = user.FullName,
                Summary = $"{VerificationRules.MaxAttempts} yanlış deneme",
                Details = [new AuditLogDetail { Label = "Amaç", Value = DescribePurpose(purpose) }],
                CompanyId = user.CompanyId,
                ActorKind = ActorKindForRequest()
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new CodeVerifyResult(CodeVerifyStatus.AttemptsExhausted);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CodeVerifyResult(CodeVerifyStatus.WrongCode, remaining);
    }

    // Hesap sınırı: kayıt hesap başına saatte en fazla bir kez yazılır (saldırı sürerse kayıt tablosu dolmasın)
    private async Task RecordLimitReachedAsync(AppUser user, int lastHour, int lastDay, DateTime now, CancellationToken cancellationToken)
    {
        bool alreadyWritten = await auditLogStore.ExistsSinceAsync(
            AuditEvents.SmsLimitReached.Code, now.AddHours(-1), user.Id, null, cancellationToken);
        if (alreadyWritten)
        {
            return;
        }

        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.SmsLimitReached,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = $"Son 1 saatte {lastHour}, son 24 saatte {lastDay} SMS",
            Details =
            [
                new AuditLogDetail { Label = "Son 1 saat", Value = lastHour.ToString(Turkish) },
                new AuditLogDetail { Label = "Son 24 saat", Value = lastDay.ToString(Turkish) },
                new AuditLogDetail { Label = "Sınır", Value = $"Saatte {VerificationRules.HourlySmsLimit}, günde {VerificationRules.DailySmsLimit}" }
            ],
            CompanyId = user.CompanyId,
            ActorKind = ActorKindForRequest()
        }, cancellationToken);
    }

    // Aynı IP'den 10 dakikada 3+ farklı hesap: Kritik uyarı, IP başına 10 dakikada bir
    private async Task CheckPumpingAsync(AppUser user, DateTime now, CancellationToken cancellationToken)
    {
        IPAddress? ipAddress = requestContext.IpAddress;
        if (ipAddress is null)
        {
            return;
        }

        DateTime since = now - VerificationRules.PumpingWindow;
        int accountCount = await codeStore.CountUsersFromIpSinceAsync(ipAddress, since, cancellationToken);
        if (accountCount < VerificationRules.PumpingAccountLimit)
        {
            return;
        }

        bool alreadyWritten = await auditLogStore.ExistsSinceAsync(
            AuditEvents.SmsPumpingSuspected.Code, since, null, ipAddress, cancellationToken);
        if (alreadyWritten)
        {
            return;
        }

        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.SmsPumpingSuspected,
            TargetType = AuditTargetType.IpAddress,
            TargetName = ipAddress.ToString(),
            Summary = $"Son 10 dakikada {accountCount} farklı hesaba kod istendi",
            Details =
            [
                new AuditLogDetail { Label = "Hesap sayısı", Value = accountCount.ToString(Turkish) },
                new AuditLogDetail { Label = "Süre", Value = "Son 10 dakika" }
            ],
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.System
        }, cancellationToken);
    }

    // Şifremi unuttum (P4) giriş yapılmadan çağrılır: işlemi yapan "Oturum açılmadı" görünür
    private AuditActorKind? ActorKindForRequest()
    {
        return currentUser.IsAuthenticated ? null : AuditActorKind.Anonymous;
    }

    private static string DescribePurpose(VerificationPurpose purpose)
    {
        return purpose switch
        {
            VerificationPurpose.PasswordReset => "Şifre sıfırlama",
            VerificationPurpose.PasswordChange => "Şifre değiştirme",
            VerificationPurpose.EmailChange => "E-posta değiştirme",
            VerificationPurpose.PhoneChangeEmail => "Telefon değiştirme (e-posta kodu)",
            VerificationPurpose.PhoneChangeNewPhone => "Telefon değiştirme (yeni numara)",
            _ => purpose.ToString()
        };
    }
}