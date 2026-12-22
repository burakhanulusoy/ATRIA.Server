namespace ATRIA.Application.Contracts.Infrastructure;

// Cloudflare Turnstile: "bu isteği bir insan mı gönderdi?" (bot doğrulaması, işlem kaydı 5b).
// Tarayıcıdaki kutucuk bir token üretir; API bu token'ı secret key'le Cloudflare'in Siteverify adresine sorar.
// Uygulaması Infrastructure'da (CloudflareTurnstileVerifier). Kararlar: proje notları, "Turnstile kararları (19 Aralık 2026)".
public interface ITurnstileVerifier
{
    // remoteIp: isteği yapanın gerçek IP'si (Cloudflare adımından sonra doğru); bilinmiyorsa null
    Task<TurnstileVerdict> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken = default);
}

public enum TurnstileVerdict
{
    Passed = 1,       // Cloudflare "insan" dedi
    Missing = 2,      // İstekte token yok
    Rejected = 3,     // Token geçersiz, süresi dolmuş ya da daha önce kullanılmış
    Unavailable = 4   // Cloudflare'e ulaşılamadı ya da 5 saniyede cevap gelmedi: istek yine de reddedilir
}