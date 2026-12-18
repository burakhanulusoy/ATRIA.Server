using ATRIA.API.Security;
using ATRIA.Application.Base;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace ATRIA.API.Registrations;

// API kapısındaki güvenlik: istek sınırı (429) ve geçersiz token (401) kaydı. 403 kaydı ForbiddenAuditMiddleware'de.
// Kararlar: proje notları, "İşlem kaydı 2. adım kararları (17 Aralık 2026)".
public static class SecurityRegistrations
{
    private const string RateLimitedMessage = "Çok fazla istek gönderildi. Lütfen biraz bekleyip tekrar deneyin.";

    public static IServiceCollection AddSecurityAudit(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<SecurityEventRecorder>();

        AddInvalidTokenAudit(services);
        AddRateLimits(services);

        return services;
    }

    // JWT doğrulaması Infrastructure'da kurulu; buradan sadece "doğrulanamadı" olayı eklenir.
    // PostConfigure: Infrastructure'daki ayardan SONRA çalışır, oradaki OnMessageReceived (SignalR) yerinde kalır.
    private static void AddInvalidTokenAudit(IServiceCollection services)
    {
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Events ??= new JwtBearerEvents();
            options.Events.OnAuthenticationFailed = async context =>
            {
                string? reason = DescribeTokenFailure(context.Exception);
                if (reason is null)
                {
                    return;
                }

                SecurityEventRecorder recorder = context.HttpContext.RequestServices.GetRequiredService<SecurityEventRecorder>();
                await recorder.RecordInvalidTokenAsync(context.HttpContext, reason);
            };
        });
    }

    // Kayda yazılacak sebep. Süresi dolmuş token olağandır (Angular yeniler), kaydedilmez: null.
    private static string? DescribeTokenFailure(Exception exception)
    {
        if (exception is SecurityTokenExpiredException || exception is SecurityTokenNotYetValidException)
        {
            return null;
        }

        if (exception is SecurityTokenInvalidSignatureException)
        {
            return "İmza geçersiz";
        }

        if (exception is SecurityTokenMalformedException || exception is ArgumentException)
        {
            return "Biçim hatalı";
        }

        if (exception is SecurityTokenInvalidIssuerException || exception is SecurityTokenInvalidAudienceException)
        {
            return "Başka bir uygulamaya ait";
        }

        return "Doğrulanamadı";
    }

    // .NET'in kendi istek sınırlayıcısı; sayaçlar bellekte (Redis gelince oraya taşınır).
    private static void AddRateLimits(IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(CreateGlobalPartition);

            options.AddPolicy(RateLimitPolicies.Login, context =>
            {
                return CreateIpPartition(context, RateLimitPolicies.Login, RateLimitPolicies.LoginPermitLimit);
            });

            options.AddPolicy(RateLimitPolicies.Auth, context =>
            {
                return CreateIpPartition(context, RateLimitPolicies.Auth, RateLimitPolicies.AuthPermitLimit);
            });


            options.AddPolicy(RateLimitPolicies.VerificationCode, context =>
            {
                return CreateIpPartition(context, RateLimitPolicies.VerificationCode, RateLimitPolicies.VerificationCodePermitLimit);
            });

            options.OnRejected = OnRejectedAsync;
        });
    }

    // Genel sınır: kişi başına, giriş yapılmamışsa IP başına. Kendi kuralı olan endpoint (giriş, yenileme) burada sayılmaz.
    private static RateLimitPartition<string> CreateGlobalPartition(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null)
        {
            return RateLimitPartition.GetNoLimiter("own-policy");
        }

        string? userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        string key = userId is null ? $"ip:{context.Connection.RemoteIpAddress}" : $"user:{userId}";

        return RateLimitPartition.GetFixedWindowLimiter(key, _ => CreateWindow(RateLimitPolicies.GlobalPermitLimit));
    }

    private static RateLimitPartition<string> CreateIpPartition(HttpContext context, string policyName, int permitLimit)
    {
        string key = $"{policyName}:{context.Connection.RemoteIpAddress}";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => CreateWindow(permitLimit));
    }

    // Dakikalık pencere; sıra yok, sınır dolunca hemen 429.
    private static FixedWindowRateLimiterOptions CreateWindow(int permitLimit)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = RateLimitPolicies.Window,
            QueueLimit = 0
        };
    }

    // 429 cevabı: Retry-After (saniye) ve her yerdeki gibi BaseResult gövdesi; sonra işlem kaydı.
    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        HttpContext httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            int seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        await httpContext.Response.WriteAsJsonAsync(BaseResult<object>.Fail(RateLimitedMessage), cancellationToken);

        SecurityEventRecorder recorder = httpContext.RequestServices.GetRequiredService<SecurityEventRecorder>();
        await recorder.RecordRateLimitedAsync(httpContext, RateLimitPolicies.Find(httpContext));
    }
}