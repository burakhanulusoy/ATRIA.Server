using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace ATRIA.Infrastructure.Services.Jwt;

// Kullanıcıya JWT token üretir. Token'ın içine konan bilgiler (claim'ler) sonraki her istekte
// CurrentUserService tarafından okunacak: kullanıcı Id'si, şirket Id'si, roller.
//
// IOptions<JwtOptions>: Secrets.json'daki "JwtOptions" bölümünü DI'dan alırız; .Value ile içine ulaşırız.
public class JwtService(IOptions<JwtOptions> jwtOptions) : IJwtService
{
    public JwtToken CreateToken(AppUser user, IList<string> roles)
    {
        JwtOptions options = jwtOptions.Value;

        // ---------- 1) TOKEN'IN İÇİNE YAZILACAK BİLGİLER (CLAIM'LER) ----------
        var claims = new List<Claim>
        {
            // Kullanıcı Id'si → CurrentUserService.UserId bunu okur
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),

            // Ad soyad (loglarda ve gerektiğinde kolaylık)
            new Claim(ClaimTypes.Name, user.FullName),

            // Jti: token'ın kendi benzersiz kimliği. İleride bir token'ı tek başına geçersiz kılmak istersek işe yarar.
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Şirket Id'si → CurrentUserService.CompanyId bunu okur → şirket filtresi bunu kullanır.
        // Uygulama sahibinin şirketi yok; ona bu claim hiç eklenmez (CompanyId null kalır, filtre hiçbir şey göstermez).
        if (user.CompanyId != null)
        {
            claims.Add(new Claim(ClaimNames.CompanyId, user.CompanyId.Value.ToString()));
        }

        // Roller → IsInRole ve endpoint yetkileri bunu okur. Bir kişinin birden çok rolü olabilir; her biri ayrı claim.
        foreach (string role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // ---------- 2) İMZA ----------
        // Gizli anahtardan imza anahtarı oluştur. HmacSha256: token içeriği + anahtar → imza.
        // İçerikte tek harf değişirse imza tutmaz ve token reddedilir (sahte token'a karşı koruma).
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // ---------- 3) TOKEN'I OLUŞTUR ----------
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(options.ExpireInMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = options.Issuer,
            Audience = options.Audience,
            Expires = expiresAt,
            SigningCredentials = signingCredentials
        };

        // JsonWebTokenHandler: .NET'in güncel token sınıfı (ZenBlog'daki JwtSecurityTokenHandler'ın yeni ve daha hızlı hali).
        string token = new JsonWebTokenHandler().CreateToken(tokenDescriptor);

        return new JwtToken(token, expiresAt);
    }
}