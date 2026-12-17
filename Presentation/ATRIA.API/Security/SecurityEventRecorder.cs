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
    public async Task RecordRateLimitedAsync(HttpContext httpContext, string policyName)
    {
        if (!TryTakeSlot(httpContext, $"rate-limited:{policyName}"))
        {
            return;
        }

        bool isAuthenticated = httpContext.User.Identity?.IsAuthenticated == true;

        await WriteAsync(new AuditEntry
        {
            Event = AuditEvents.RateLimited,
            TargetType = AuditTargetType.ApiEndpoint,
            TargetName = DescribeEndpoint(httpContext),
            Details = [new AuditLogDetail { Label = "Kural", Value = RateLimitPolicies.Describe(policyName) }],
            ActorKind = isAuthenticated ? null : AuditActorKind.Anonymous
        });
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