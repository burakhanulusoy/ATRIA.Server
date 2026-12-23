using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Infrastructure;

// Token işleri. Arayüz Application'da, uygulaması Infrastructure'da.
public interface IJwtService
{
    JwtToken CreateToken(AppUser user, IList<string> roles);

    // Rastgele bir refresh token üretir; kendisini, hash'ini ve bitiş zamanını döner.
    GeneratedRefreshToken CreateRefreshToken(bool rememberMe);

    // Gelen refresh token'ı hash'ler (veritabanındaki hash ile karşılaştırmak için).
    string HashRefreshToken(string refreshToken);
}

public record JwtToken(string Value, DateTime ExpiresAt);

// Value → kullanıcıya gider (bir kez), Hash → veritabanına yazılır.
public record GeneratedRefreshToken(string Value, string Hash, DateTime ExpiresAt);