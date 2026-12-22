using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.Infrastructure.Services.Turnstile;

// Turnstile:Enabled false iken çalışır (SADECE geliştirme): her isteği geçirir, Cloudflare'e sormaz, token aramaz.
// Angular'da giriş sayfası yazılana kadar Postman'le giriş yapılabilsin diye var.
// Canlıda hiç kullanılamaz: TurnstileServiceRegistration, kapalı ayarla uygulamayı açtırmaz.
public class DisabledTurnstileVerifier : ITurnstileVerifier
{
    public Task<TurnstileVerdict> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(TurnstileVerdict.Passed);
    }
}