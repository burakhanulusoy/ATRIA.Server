using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Auth.Services;

// Giriş kodunun gönderilmesi ve doğrulanması. Kod önce SMS'le gider; kişi isterse e-postayla YENİ kod alır.
// Bir anda tek açık kod olur: yeni kanaldan kod gidince diğer kanalın kodu geçersiz kalır.
// Sınırlar (3 dakika, 5 deneme, 60 saniye, saatte 5 / günde 10) VerificationCodeService'te.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class LoginCodeService(
    VerificationCodeService codeService,
    BackupCodeService backupCodes)
{
    private const int CodeLength = 6;

    // İlk girişte (ve güvenliğe alınıp yeniden açılan hesapta) e-posta kapalı: geçici şifre de aynı posta kutusunda
    public static bool CanUseEmail(AppUser user)
    {
        return user.Status != AccountStatus.PendingFirstLogin && !string.IsNullOrWhiteSpace(user.Email);
    }

    public async Task<LoginChallengeResult> SendAsync(
        AppUser user, VerificationChannel channel, IssuedLoginTicket ticket, CancellationToken cancellationToken)
    {
        LoginChallengeResult result = await SendCodeAsync(user, channel, ticket, cancellationToken);

        // Uygulama sahibinin kullanılmamış yedek kodu varsa ekranda "Yedek kod kullan" seçeneği çıkar
        if (BackupCodeService.IsAvailableFor(user))
        {
            BackupCodeStatus status = await backupCodes.GetStatusAsync(user.Id, cancellationToken);
            result.CanUseBackupCode = status.Remaining > 0;
        }

        return result;
    }

    private async Task<LoginChallengeResult> SendCodeAsync(
        AppUser user, VerificationChannel channel, IssuedLoginTicket ticket, CancellationToken cancellationToken)
    {
        VerificationPurpose purpose = PurposeFor(channel);
        string? destination = DestinationFor(user, channel);
        if (string.IsNullOrWhiteSpace(destination))
        {
            return BuildResult(user, channel, ticket, LoginCodeStatus.SendFailed, null, null);
        }

        CodeSendResult sent = channel == VerificationChannel.Sms
            ? await codeService.SendSmsAsync(user, purpose, destination, cancellationToken)
            : await codeService.SendEmailAsync(user, purpose, destination, cancellationToken);

        switch (sent.Status)
        {
            case CodeSendStatus.Sent:
                await codeService.InvalidateAsync(user, OtherPurpose(purpose), cancellationToken);
                return BuildResult(user, channel, ticket, LoginCodeStatus.Sent, sent.ExpiresAt, sent.ResendAvailableAt);

            case CodeSendStatus.TooSoon:
                // Kişi 60 saniye içinde yeniden giriş yaptı: elindeki kod hâlâ geçerliyse onu kullanır
                OpenCode? open = await codeService.FindOpenCodeAsync(user, purpose, destination, cancellationToken);
                if (open is not null)
                {
                    return BuildResult(user, channel, ticket, LoginCodeStatus.AlreadySent, open.ExpiresAt, open.ResendAvailableAt);
                }

                DateTime availableAt = DateTime.UtcNow.AddSeconds(sent.RetryAfterSeconds ?? 0);
                return BuildResult(user, channel, ticket, LoginCodeStatus.TooSoon, null, availableAt);

            case CodeSendStatus.LimitReached:
                return BuildResult(user, channel, ticket, LoginCodeStatus.LimitReached, null, null);

            default:
                return BuildResult(user, channel, ticket, LoginCodeStatus.SendFailed, null, null);
        }
    }

    // Kod hangi kanaldan gittiyse onunla doğrulanır; istemciden kanal alınmaz
    public async Task<LoginCodeVerification> VerifyAsync(AppUser user, string code, CancellationToken cancellationToken)
    {
        VerificationChannel channel = await FindOpenChannelAsync(user, cancellationToken);
        string destination = DestinationFor(user, channel) ?? string.Empty;

        CodeVerifyResult result = await codeService.VerifyAsync(user, PurposeFor(channel), code, destination, cancellationToken);
        return new LoginCodeVerification(result, channel);
    }

    private async Task<VerificationChannel> FindOpenChannelAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (CanUseEmail(user) &&
            await codeService.HasOpenCodeAsync(user, VerificationPurpose.LoginEmail, user.Email!, cancellationToken))
        {
            return VerificationChannel.Email;
        }

        return VerificationChannel.Sms;
    }

    private static LoginChallengeResult BuildResult(
        AppUser user, VerificationChannel channel, IssuedLoginTicket ticket,
        LoginCodeStatus status, DateTime? codeExpiresAt, DateTime? resendAvailableAt)
    {
        bool canUseEmail = CanUseEmail(user);
        string sentTo = channel == VerificationChannel.Sms ? ContactMask.Phone(user.PhoneNumber) : ContactMask.Email(user.Email);

        return new LoginChallengeResult
        {
            LoginTicket = ticket.Value,
            TicketExpiresAt = ticket.ExpiresAt,
            Status = status,
            Message = LoginCodeMessages.ForStatus(status, channel, sentTo, canUseEmail),
            Channel = channel,
            SentTo = sentTo,
            CodeLength = CodeLength,
            CodeExpiresAt = codeExpiresAt,
            ResendAvailableAt = resendAvailableAt,
            CanUseEmail = canUseEmail,
            MaskedEmail = canUseEmail ? ContactMask.Email(user.Email) : null
        };
    }

    private static string? DestinationFor(AppUser user, VerificationChannel channel)
    {
        return channel == VerificationChannel.Sms ? user.PhoneNumber : user.Email;
    }

    private static VerificationPurpose PurposeFor(VerificationChannel channel)
    {
        return channel == VerificationChannel.Sms ? VerificationPurpose.LoginSms : VerificationPurpose.LoginEmail;
    }

    private static VerificationPurpose OtherPurpose(VerificationPurpose purpose)
    {
        return purpose == VerificationPurpose.LoginSms ? VerificationPurpose.LoginEmail : VerificationPurpose.LoginSms;
    }
}

// Doğrulamanın sonucu ve kodun geldiği kanal (işlem kaydındaki "Doğrulama" satırı için)
public record LoginCodeVerification(CodeVerifyResult Result, VerificationChannel Channel);