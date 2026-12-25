using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.SecurityMonitoring.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Handlers;

public class RefreshTokenCommandHandler(
    UserManager<AppUser> userManager,
    IRepository<RefreshToken> refreshTokenRepository,
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    IJwtService jwtService,
    IImageStorage imageStorage,
    IAuditLog auditLog,
    SecurityAlertNotifier alertNotifier)
    : IRequestHandler<RefreshTokenCommand, BaseResult<LoginResult>>
{
    private const string SessionExpiredMessage = "Oturumun sona erdi. Lütfen tekrar giriş yap.";

    public async Task<BaseResult<LoginResult>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BaseResult<LoginResult>.Unauthorized(SessionExpiredMessage);
        }

        // 1) Gelen token'ı hash'le ve veritabanında ara (token'ın kendisi veritabanında yok, sadece hash'i var).
        string tokenHash = jwtService.HashRefreshToken(request.RefreshToken);
        RefreshToken? storedToken = await refreshTokenRepository.GetFirstAsync(t => t.TokenHash == tokenHash, t => t.User);

        if (storedToken == null)
        {
            return BaseResult<LoginResult>.Unauthorized(SessionExpiredMessage);
        }

        DateTime now = DateTime.UtcNow;

        // 2) TEKRAR KULLANIM: Token daha önce iptal edilmiş ama biri yine kullanmaya çalışıyor.
        //    Rotation'da her token bir kez kullanılır; ikinci kullanım = token çalınmış olabilir.
        //    Önlem: bu kullanıcının BÜTÜN aktif refresh token'larını iptal et (her yerden yeniden giriş gerekir).
        //    İşlem kaydına Kritik olarak düşer; kayıt iptallerle aynı SaveChanges'te yazılır.
        if (storedToken.RevokedAt != null)
        {
            int closedSessions = await RevokeAllActiveTokensAsync(storedToken.UserId, now);
            AuditLog record = await AddReuseRecordAsync(storedToken.User, closedSessions, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await alertNotifier.NotifyAsync(AuditEvents.RefreshTokenReused, record, $"Kapatılan oturum: {closedSessions}");
            return BaseResult<LoginResult>.Unauthorized(SessionExpiredMessage);
        }

        // 3) Süresi dolmuş mu?
        if (storedToken.ExpiresAt <= now)
        {
            return BaseResult<LoginResult>.Unauthorized(SessionExpiredMessage);
        }

        // 4) Bu arada hesap kapatıldıysa yenileme yok.
        AppUser user = storedToken.User;
        if (user.Status == AccountStatus.Closed)
        {
            storedToken.RevokedAt = now;
            refreshTokenRepository.Update(storedToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return BaseResult<LoginResult>.Forbidden("Hesabınız kapatılmış. Şirketinizin yöneticisi veya İK ile iletişime geçin.");
        }


        // Hesap güvenliğe alındıysa (Profilim P8) yenileme yok. Token'lar o anda iptal edildi; bu ikinci güvence.
        if (user.SecuredAt is not null)
        {
            storedToken.RevokedAt = now;
            refreshTokenRepository.Update(storedToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            bool isManager = await userManager.IsInRoleAsync(user, RoleNames.Manager);
            return BaseResult<LoginResult>.Forbidden(SecureAccountMessages.LoginClosedFor(isManager));
        }

        // 5) ROTATION: Eski token'ı iptal et, aynı süre türüyle (30 gün / 12 saat) yenisini üret.
        storedToken.RevokedAt = now;
        refreshTokenRepository.Update(storedToken);

        GeneratedRefreshToken newRefreshToken = jwtService.CreateRefreshToken(storedToken.IsRememberMe);
        refreshTokenRepository.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newRefreshToken.Hash,
            ExpiresAt = newRefreshToken.ExpiresAt,
            IsRememberMe = storedToken.IsRememberMe
        });

        // İkisi (eski iptal + yeni kayıt) TEK kayıtta yazılır: ya ikisi birden olur ya hiçbiri (UnitOfWork'ün faydası).
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 6) Yeni access token. Kullanıcının GÜNCEL durumuyla üretilir: rolü değiştiyse yeni token'da yeni rol olur.
        LoginResult result = await LoginResultBuilder.BuildAsync(user, userManager, jwtService, companyRepository, imageStorage);
        result.RefreshToken = newRefreshToken.Value;
        result.RefreshTokenExpiresAt = newRefreshToken.ExpiresAt;

        return BaseResult<LoginResult>.Success(result);
    }

    // Kullanıcının iptal edilmemiş ve süresi dolmamış bütün refresh token'larını iptal eder; kaç tane olduğunu döner.
    // GetWhereAsync takip etmeden (AsNoTracking) getiriyor; Update ile EF'e "bunları güncelle" diyoruz.
    private async Task<int> RevokeAllActiveTokensAsync(Guid userId, DateTime now)
    {
        List<RefreshToken> activeTokens = await refreshTokenRepository.GetWhereAsync(
            t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now);

        foreach (RefreshToken token in activeTokens)
        {
            token.RevokedAt = now;
            refreshTokenRepository.Update(token);
        }

        return activeTokens.Count;
    }

    // Kullanılmış token'ı getiren kim bilinmiyor (token çalınmış olabilir): işlemi yapan "Oturum açılmadı", hedef hesabın sahibi.
    private async Task<AuditLog> AddReuseRecordAsync(AppUser user, int closedSessions, CancellationToken cancellationToken)
    {
        return await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.RefreshTokenReused,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = "Hesabın bütün oturumları kapatıldı",
            Details = [new AuditLogDetail { Label = "Kapatılan oturum", Value = closedSessions.ToString() }],
            CompanyId = user.CompanyId,
            ActorKind = AuditActorKind.Anonymous
        }, cancellationToken);
    }
}