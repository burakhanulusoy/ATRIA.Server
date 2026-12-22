using ATRIA.Infrastructure.Options;
using MailKit.Security;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MailKitSmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace ATRIA.Infrastructure.Services.SystemHealth.Checks;

// SMTP: posta sunucusuna SmtpEmailService ile aynı biçimde bağlanır, e-posta GÖNDERMEZ.
// Şifreyle giriş saatte bir denenir: Gmail çok sık girişi sınırlar, o sınır gerçek e-postalarımızı da durdurabilir.
// Giriş başarısızsa sonraki kontrolde yine denenir. Singleton: son başarılı girişin anını hatırlar.
public class SmtpHealthCheck(IOptions<EmailOptions> emailOptions) : IHealthCheck
{
    private static readonly TimeSpan LoginInterval = TimeSpan.FromHours(1);
    private DateTime lastLoginAt = DateTime.MinValue;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        EmailOptions options = emailOptions.Value;

        using var client = new MailKitSmtpClient();
        await client.ConnectAsync(options.Host, options.Port, SecureSocketOptions.StartTls, cancellationToken);

        if (DateTime.UtcNow - lastLoginAt >= LoginInterval)
        {
            await client.AuthenticateAsync(options.UserName, options.Password, cancellationToken);
            lastLoginAt = DateTime.UtcNow;
        }

        await client.DisconnectAsync(true, cancellationToken);
        return HealthCheckResult.Healthy();
    }
}