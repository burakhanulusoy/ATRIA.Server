using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Auth.Services;

// Kişinin oturumlarını kapatmanın ortak yolu (şifre sıfırlama P4, şifre değiştirme P5, hesap kapatma).
//   1) RevokeRefreshTokensAsync: açık refresh token'ları iptal olarak işaretler (KAYDETMEZ; çağıranın kaydıyla yazılır)
//   2) çağıran güvenlik damgasını yeniler ve kaydeder (UpdateSecurityStampAsync)
//   3) AfterStampChangedAsync: damga önbelleğini siler (eski erişim token'ları bir sonraki istekte 401 alır) ve
//      kişinin açık sekmelerine SessionsChanged gönderir
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class SessionTerminator(
    IRepository<RefreshToken> refreshTokenRepository,
    ISessionStampValidator stampValidator,
    ISessionNotifier sessionNotifier)
{
    // İptal edilen token'ları döner (sayısı kayda yazılır; "Oturumum açık kalsın" bilgisi de buradan okunabilir)
    public async Task<IReadOnlyList<RefreshToken>> RevokeRefreshTokensAsync(Guid userId, DateTime nowUtc)
    {
        // GetWhereAsync takip etmeyen liste döner; değişikliği Update ile bildiriyoruz
        List<RefreshToken> activeTokens = await refreshTokenRepository.GetWhereAsync(t => t.UserId == userId && t.RevokedAt == null);
        foreach (RefreshToken token in activeTokens)
        {
            token.RevokedAt = nowUtc;
            refreshTokenRepository.Update(token);
        }

        return activeTokens;
    }

    // Damga KAYDEDİLDİKTEN sonra çağrılır
    public async Task AfterStampChangedAsync(Guid userId)
    {
        await stampValidator.ForgetAsync(userId);
        await sessionNotifier.SessionsChangedAsync(userId);
    }
}