using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.SecurityMonitoring.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;

namespace ATRIA.Application.Features.Verification.Services;

// Doğrulama kodu altyapısı: gönderme, sınırlar ve doğrulama. P4-P7'nin handler'ları bunu kullanır.
//
// Kurallar (VerificationRules): 6 hane, 3 dakika, 5 deneme, aynı amaçla 60 saniyede bir; hesap başına SMS ve e-posta
// kanalı ayrı ayrı saatte 5 ve günde 10; yeni kod eskisini geçersiz kılar; kod amacına ve gittiği numaraya ya da adrese
// bağlı; HMAC özetiyle saklanır. IP başına dakikada 5 istek sınırı endpoint'teki rate limiter kuralında (verification-code).
//
// SMS kodunu TurkeySMS üretir; e-posta kodunu biz üretip beklemeden (kuyruksuz) göndeririz: kod Hangfire tablosunda da durmaz.
//
// Kayıtlar: SMS sınırı aşılınca security.sms_limit_reached (hesap başına saatte bir), aynı IP'den 10 dakikada
// 3+ hesaba SMS kodu istenince auth.sms_pumping_suspected (IP başına 10 dakikada bir), 5 hak bitince auth.verification_failed.
// Kararlar: proje notları, "Profilim P3 kararları" ve "Profilim P6 kararları (18 Aralık 2026)".
public class VerificationCodeService(
    IVerificationCodeStore codeStore,
    IVerificationCodeSender codeSender,
    IEmailService emailService,
    IRepository<Company> companyRepository,
    VerificationCodeHasher hasher,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    IAuditLogStore auditLogStore,
    IRequestContext requestContext,
    ICurrentUserService currentUser,
    SecurityAlertNotifier alertNotifier,
    ILogger<VerificationCodeService> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const int EmailCodeLength = 6;

    // SMS ile kod gönderir. phoneNumber: kodun gideceği numara (+905321234567); P7'de yeni numara, diğerlerinde kayıtlı numara.
    public async Task<CodeSendResult> SendSmsAsync(
        AppUser user, VerificationPurpose purpose, string phoneNumber, CancellationToken cancellationToken)
    {
        EnsureChannel(purpose, VerificationChannel.Sms);

        return await SendAsync(user, purpose, VerificationChannel.Sms, phoneNumber, async () =>
        {
            // Kodu TurkeySMS üretir (geliştirmede LogCodeSender)
            VerificationCodeSendResult sent = await codeSender.SendAsync(phoneNumber, cancellationToken);
            return sent.Succeeded ? sent.Code : null;
        }, cancellationToken);
    }

    // E-posta ile kod gönderir. email: kodun gideceği adres (P6'da yeni adres, P7'de kayıtlı adres).
    public async Task<CodeSendResult> SendEmailAsync(
        AppUser user, VerificationPurpose purpose, string email, CancellationToken cancellationToken)
    {
        EnsureChannel(purpose, VerificationChannel.Email);

        return await SendAsync(user, purpose, VerificationChannel.Email, email, async () =>
        {
            string code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString($"D{EmailCodeLength}");
            try
            {
                VerificationCodeEmail message = await BuildCodeEmailAsync(user, email, purpose, code);
                await emailService.SendVerificationCodeAsync(message, cancellationToken);
                return code;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Adres ve kod log'a yazılmaz
                logger.LogWarning(exception, "Doğrulama kodu e-postası gönderilemedi (kişi {UserId}).", user.Id);
                return null;
            }
        }, cancellationToken);
    }

    // Kişinin bu amaçla, bu hedefe gönderilmiş açık (kullanılmamış, geçersiz kılınmamış) bir kodu var mı?
    // P6'da e-posta kodunu tekrar göndermeden önce: yeni adrese kod ancak telefon kodu doğrulandıysa gitmiş olur.
    public async Task<bool> HasOpenCodeAsync(
        AppUser user, VerificationPurpose purpose, string destination, CancellationToken cancellationToken)
    {
        VerificationCode? active = await codeStore.GetActiveAsync(user.Id, purpose, cancellationToken);
        return active is not null && VerificationCodeHasher.AreEqual(active.DestinationHash, hasher.HashDestination(destination));
    }

    // Kişinin elindeki hâlâ geçerli kod (kullanılmamış, süresi dolmamış, bu hedefe gönderilmiş); yoksa null.
    // Girişte: 60 saniye dolmadan yeniden giriş yapan kişi az önce gelen kodu kullanabilsin.
    public async Task<OpenCode?> FindOpenCodeAsync(
        AppUser user, VerificationPurpose purpose, string destination, CancellationToken cancellationToken)
    {
        VerificationCode? active = await codeStore.GetActiveAsync(user.Id, purpose, cancellationToken);
        if (active is null
            || active.ExpiresAt <= DateTime.UtcNow
            || !VerificationCodeHasher.AreEqual(active.DestinationHash, hasher.HashDestination(destination)))
        {
            return null;
        }

        return new OpenCode(active.ExpiresAt, active.CreatedAt + VerificationRules.ResendInterval);
    }

    // Kişinin bu amaçtaki açık kodunu geçersiz kılar (girişte kod e-postayla istenince SMS'teki kod)
    public Task InvalidateAsync(AppUser user, VerificationPurpose purpose, CancellationToken cancellationToken)
    {
        return codeStore.InvalidateActiveAsync(user.Id, purpose, DateTime.UtcNow, cancellationToken);
    }

    // İki kanalın ortak akışı: 60 saniye, kanal sınırı, gönder, eskiyi geçersiz kıl, özeti kaydet.
    // deliver: kodu gönderir ve gönderilen kodu döner; gönderilemezse null (kayıt açılmaz, sınıra sayılmaz).
    private async Task<CodeSendResult> SendAsync(
        AppUser user, VerificationPurpose purpose, VerificationChannel channel, string destination,
        Func<Task<string?>> deliver, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        // 1) Aynı amaçla 60 saniye dolmadan yeni kod yok
        DateTime? lastSentAt = await codeStore.GetLastSentAtAsync(user.Id, purpose, cancellationToken);
        if (lastSentAt is not null && now - lastSentAt.Value < VerificationRules.ResendInterval)
        {
            int seconds = (int)Math.Ceiling((VerificationRules.ResendInterval - (now - lastSentAt.Value)).TotalSeconds);
            return new CodeSendResult(CodeSendStatus.TooSoon, RetryAfterSeconds: seconds);
        }

        // 2) Kanalın saatlik ve günlük sınırı (o kanaldaki bütün amaçlar)
        int lastHour = await codeStore.CountSentSinceAsync(user.Id, channel, now.AddHours(-1), cancellationToken);
        int lastDay = await codeStore.CountSentSinceAsync(user.Id, channel, now.AddDays(-1), cancellationToken);
        bool isSms = channel == VerificationChannel.Sms;
        int hourlyLimit = isSms ? VerificationRules.HourlySmsLimit : VerificationRules.HourlyEmailLimit;
        int dailyLimit = isSms ? VerificationRules.DailySmsLimit : VerificationRules.DailyEmailLimit;

        if (lastHour >= hourlyLimit || lastDay >= dailyLimit)
        {
            if (isSms)
            {
                await RecordLimitReachedAsync(user, lastHour, lastDay, now, cancellationToken);
            }

            return new CodeSendResult(CodeSendStatus.LimitReached);
        }

        // 3) Gönder; başarısızsa kayıt açılmaz, sınıra da sayılmaz
        string? sentCode = await deliver();
        if (sentCode is null)
        {
            return new CodeSendResult(CodeSendStatus.SendFailed);
        }

        // 4) Eski açık kodlar geçersiz, yenisi kaydedilir (kodun kendisi değil özeti)
        await codeStore.InvalidateActiveAsync(user.Id, purpose, now, cancellationToken);

        var code = new VerificationCode
        {
            UserId = user.Id,
            Purpose = purpose,
            Channel = channel,
            DestinationHash = hasher.HashDestination(destination),
            ExpiresAt = now + VerificationRules.CodeLifetime,
            IpAddress = requestContext.IpAddress
        };
        code.CodeHash = hasher.HashCode(code.Id, purpose, sentCode);

        codeStore.Add(code);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 5) Aynı IP'den birçok hesaba SMS kodu isteniyor mu (SMS kredisini tüketme saldırısı)
        if (isSms && !VerificationRules.IsLogin(purpose))
        {
            await CheckPumpingAsync(user, now, cancellationToken);
        }

        return new CodeSendResult(CodeSendStatus.Sent, code.ExpiresAt, now + VerificationRules.ResendInterval);
    }

    // Programlama hatasına karşı: e-posta amacı SMS ile (ya da tersi) gönderilmez
    private static void EnsureChannel(VerificationPurpose purpose, VerificationChannel expected)
    {
        if (VerificationRules.ChannelFor(purpose) != expected)
        {
            throw new InvalidOperationException($"{purpose} kodu {VerificationRules.ChannelFor(purpose)} kanalıyla gönderilir.");
        }
    }

    private async Task<VerificationCodeEmail> BuildCodeEmailAsync(AppUser user, string email, VerificationPurpose purpose, string code)
    {
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

        return new VerificationCodeEmail(
            ToEmail: email,
            ToName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            Code: code,
            PurposeText: DescribePurpose(purpose),
            LifetimeMinutes: (int)VerificationRules.CodeLifetime.TotalMinutes);
    }

    // Kodu doğrular. destination: kodun gönderildiği numara ya da adres; başka bir hedefle kod geçmez.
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
        string summary = $"Son 10 dakikada {accountCount} farklı hesaba kod istendi";

        AuditLog record = await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.SmsPumpingSuspected,
            TargetType = AuditTargetType.IpAddress,
            TargetName = ipAddress.ToString(),
            Summary = summary,
            Details =
            [
                new AuditLogDetail { Label = "Hesap sayısı", Value = accountCount.ToString(Turkish) },
                new AuditLogDetail { Label = "Süre", Value = "Son 10 dakika" }
            ],
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.System
        }, cancellationToken);

        await alertNotifier.NotifyAsync(AuditEvents.SmsPumpingSuspected, record, summary);// Uygulama sahibine e-posta (Y2)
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
            VerificationPurpose.EmailChangeNewEmail => "E-posta değiştirme (yeni adres)",
            VerificationPurpose.LoginSms => "Giriş",
            VerificationPurpose.LoginEmail => "Giriş (e-posta kodu)",
            VerificationPurpose.BackupCodeRenewal => "Yedek kodları yenileme",
            VerificationPurpose.AiApiKeyChange => "Yapay zekâ anahtarını değiştirme",
            _ => purpose.ToString()
        };
    }
}