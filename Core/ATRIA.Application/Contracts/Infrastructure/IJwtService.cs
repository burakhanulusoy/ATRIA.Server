using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Infrastructure;

// Token işleri. Arayüz Application'da, uygulaması Infrastructure'da.
public interface IJwtService
{
    JwtToken CreateToken(AppUser user, IList<string> roles);

    // YENİ: Rastgele bir refresh token üretir; kendisini, hash'ini ve bitiş zamanını döner.
    GeneratedRefreshToken CreateRefreshToken(bool rememberMe);

    // YENİ: Gelen refresh token'ı hash'ler (veritabanındaki hash ile karşılaştırmak için).
    string HashRefreshToken(string refreshToken);
}

public record JwtToken(string Value, DateTime ExpiresAt);

// YENİ: Value → kullanıcıya gider (bir kez), Hash → veritabanına yazılır.
public record GeneratedRefreshToken(string Value, string Hash, DateTime ExpiresAt);