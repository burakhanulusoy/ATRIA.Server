using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Infrastructure;

// Token üretme işi. Arayüz Application'da, uygulaması Infrastructure'da (ICurrentUserService ile aynı kural):
// Application "bu kullanıcıya token üret" der; token'ın nasıl imzalandığını Infrastructure bilir.
public interface IJwtService
{
    JwtToken CreateToken(AppUser user, IList<string> roles);
}

// Üretilen token ve bitiş zamanı. Angular süreyi bilsin ki bitince kullanıcıyı giriş ekranına yönlendirebilsin.
public record JwtToken(string Value, DateTime ExpiresAt);