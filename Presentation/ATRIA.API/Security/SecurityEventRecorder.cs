using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Caching.Memory;

namespace ATRIA.API.Security;

// İsteğin kendisinde değil, API'nin kapısında yakalanan güvenlik olaylarını işlem kaydına yazar:
// geçersiz token (401), yetkisiz işlem (403), istek sınırı (429).
// Singleton: JWT olayı ve istek sınırlayıcı onu isteğin dışından çağırır.
// Her kayıt KENDİ scope'unda yazılır: isteğin DbContext'inde handler'ın yarım bıraktığı değişiklikler olabilir,
// bizim SaveChanges'imiz onları da yazmasın. Kayıt yazılamazsa cevap bozulmaz; hata sadece log'a düşer.
public class SecurityEventRecorder(
    IServiceScopeFactory scopeFactory,
    IMemoryCache memoryCache,
    ILogger<SecurityEventRecorder> logger)
{
    // Geçersiz token ve istek sınırı kayıtları aynı IP için bu sürede bir kez yazılır (veritabanı kayıt seline karşı).
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromMinutes(1);

    // Token var ama doğrulanamadı (imza, biçim, başka uygulama). Kim olduğu bilinmez: şirketsiz yazılır.
    public async Task RecordInvalidTokenAsync(HttpContext httpContext, string reason)
    {
        if (!TryTakeSlot(httpContext, "invalid-token"))
        {
            return;
        }

        await WriteAsync(new AuditEntry
        {
            Event = AuditEvents.InvalidToken,
            TargetType = AuditTargetType.ApiEndpoint,
            TargetName = DescribeEndpoint(httpContext),
            Summary = reason,
            ActorKind = AuditActorKind.Anonymous
        });
    }

    // Giriş yapmış biri yetkisi olmayan bir işlem denedi. İşlemi yapan, rolü ve şirketi token'dan.
    public async Task RecordForbiddenAsync(HttpContext httpContext)
    {
        await WriteAsync(new AuditEntry
        {
            Event = AuditEvents.Forbidden,
            TargetType = AuditTargetType.ApiEndpoint,
            TargetName = DescribeEndpoint(httpContext)
        });
    }

    // İstek sınırına takıldı. Giriş yapılmamışsa (giriş ve yenileme kuralları) şirketsiz yazılır.
    // İstek sınırına takıldı. Giriş yapılmamışsa (giriş ve yenileme kuralları) şirketsiz yazılır;
    // girişte şirket kodu biliniyorsa (LoginRequestPeek) o şirkete yazılır, müdürün "IP durumu"nda görünsün (işlem kaydı 5).
    public async Task RecordRateLimitedAsync(HttpContext httpContext, string policyName, string? companyCode = null)
    {
        if (!TryTakeSlot(httpContext, $"rate-limited:{policyName}"))
        {
            return;
        }

        bool isAuthenticated = httpContext.User.Identity?.IsAuthenticated == true;
        Guid? companyId = isAuthenticated ? null : await FindCompanyIdAsync(companyCode);

        await WriteAsync(new AuditEntry
        {
            Event = AuditEvents.RateLimited,
            TargetType = AuditTargetType.ApiEndpoint,
            TargetName = DescribeEndpoint(httpContext),
            Details = [new AuditLogDetail { Label = "Kural", Value = RateLimitPolicies.Describe(policyName) }],
            CompanyId = companyId,
            ActorKind = isAuthenticated ? null : AuditActorKind.Anonymous
        });
    }

    // Bot doğrulaması (Turnstile) geçilemedi. Oturum açılmamış biri; şirket kodu biliniyorsa (giriş, Şifremi unuttum) o şirkete yazılır.
    // Aynı IP için dakikada bir kez (bot saldırısında kayıt seli olmasın).
    public async Task RecordBotCheckFailedAsync(HttpContext httpContext, string? companyCode, TurnstileVerdict verdict)
    {
        if (!TryTakeSlot(httpContext, "bot-check"))
        {
            return;
        }

        string reason = verdict == TurnstileVerdict.Missing ? "Doğrulama token'ı yok" : "Doğrulama token'ı geçersiz ya da süresi dolmuş";

        await WriteAsync(new AuditEntry
        {
            Event = AuditEvents.BotCheckFailed,
            TargetType = AuditTargetType.ApiEndpoint,
            TargetName = DescribeEndpoint(httpContext),
            Details = [new AuditLogDetail { Label = "Neden", Value = reason }],
            CompanyId = await FindCompanyIdAsync(companyCode),
            ActorKind = AuditActorKind.Anonymous
        });
    }

    // Şirket kodundan şirket (kendi scope'unda). Kod yoksa, şirket bulunamazsa ya da okunamazsa null: kayıt şirketsiz kalır.
    private async Task<Guid?> FindCompanyIdAsync(string? companyCode)
    {
        if (string.IsNullOrEmpty(companyCode))
        {
            return null;
        }

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            IRepository<Company> companyRepository = scope.ServiceProvider.GetRequiredService<IRepository<Company>>();
            Company? company = await companyRepository.GetFirstAsync(c => c.Code == companyCode);
            return company?.Id;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İstek sınırı kaydı için şirket bulunamadı: {CompanyCode}", companyCode);
            return null;
        }
    }




    // Bu IP için bu olay son 1 dakikada yazıldıysa false. Bellekte IP başına küçük bir giriş, 1 dakika sonra kendiliğinden silinir.
    private bool TryTakeSlot(HttpContext httpContext, string kind)
    {
        string key = $"security-audit:{kind}:{httpContext.Connection.RemoteIpAddress}";
        if (memoryCache.TryGetValue(key, out _))
        {
            return false;
        }

        memoryCache.Set(key, true, RepeatWindow);
        return true;
    }

    // "GET /api/people/{id}": kayıtta id'li adres değil kalıp yazılır (hangi işlem denendiyse o görünsün).
    private static string DescribeEndpoint(HttpContext httpContext)
    {
        string path = httpContext.Request.Path.Value ?? string.Empty;
        if (httpContext.GetEndpoint() is RouteEndpoint routeEndpoint && routeEndpoint.RoutePattern.RawText is not null)
        {
            path = routeEndpoint.RoutePattern.RawText;
        }

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        string text = $"{httpContext.Request.Method} {path}";
        if (text.Length > 200)
        {
            text = text[..200];
        }

        return text;
    }

    private async Task WriteAsync(AuditEntry entry)
    {
        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            IAuditLog auditLog = scope.ServiceProvider.GetRequiredService<IAuditLog>();
            await auditLog.AddAndSaveAsync(entry);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Güvenlik olayı işlem kaydına yazılamadı: {EventCode}", entry.Event.Code);
        }
    }
}