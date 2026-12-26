using ATRIA.API.Security;
using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Helpers;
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

    // Token geçerli ama oturum bitmiş (şifre değişti, sıfırlandı, hesap kapandı): damga tutmuyor
    private const string SessionEndedReason = "session_ended";
    private const string SessionEndedMessage = "Oturumun sona erdi. Lütfen tekrar giriş yap.";

    public static IServiceCollection AddSecurityAudit(this IServiceCollection services)
    {

        services.AddSingleton<SecurityEventRecorder>();

        AddInvalidTokenAudit(services);
        AddSessionStampCheck(services);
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

    // Oturumun hemen düşmesi (Profilim P5): imzası ve süresi geçerli token'daki damga özeti kişinin GÜNCEL damgasıyla
    // karşılaştırılır (SessionStampValidator, 1 dakika önbellek). Tutmazsa 401 ve Türkçe mesaj.
    // SignalR bağlantısı kurulurken de bu çalışır; açık bağlantıdaki çağrılar SessionStampHubFilter'da.
    // Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
    private static void AddSessionStampCheck(IServiceCollection services)
    {
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Events ??= new JwtBearerEvents();

            options.Events.OnTokenValidated = async context =>
            {
                ClaimsPrincipal? principal = context.Principal;
                string? fingerprint = principal?.FindFirst(ClaimNames.SecurityStamp)?.Value;

                if (!Guid.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
                {
                    context.Fail(SessionEndedReason);
                    return;
                }

                ISessionStampValidator validator = context.HttpContext.RequestServices.GetRequiredService<ISessionStampValidator>();
                if (!await validator.IsCurrentAsync(userId, fingerprint, context.HttpContext.RequestAborted))
                {
                    context.Fail(SessionEndedReason);
                }
            };

            // Sadece damga tutmadığında cevaba mesaj yazılır; diğer 401'ler eskisi gibi boş döner
            options.Events.OnChallenge = async context =>
            {
                if (context.AuthenticateFailure?.Message != SessionEndedReason)
                {
                    return;
                }

                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(BaseResult<bool>.Unauthorized(SessionEndedMessage));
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

    // .NET'in kendi istek sınırlayıcısı; sayaçlar bütün API'lerde ortak (SharedWindowLimiter).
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

            options.AddPolicy(RateLimitPolicies.SupportForm, context =>
            {
                return CreateIpPartition(context, RateLimitPolicies.SupportForm, RateLimitPolicies.SupportFormPermitLimit);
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

        string caller = userId is null ? $"ip:{AddressKey.Create(context.Connection.RemoteIpAddress)}" : $"user:{userId}";

        return CreatePartition(context, $"{RateLimitPolicies.Global}:{caller}", RateLimitPolicies.GlobalPermitLimit);
    }

    private static RateLimitPartition<string> CreateIpPartition(HttpContext context, string policyName, int permitLimit)
    {
        return CreatePartition(context, $"{policyName}:{AddressKey.Create(context.Connection.RemoteIpAddress)}", permitLimit);
    }

    // Dakikalık pencere; sıra yok, sınır dolunca hemen 429.
    private static RateLimitPartition<string> CreatePartition(HttpContext context, string key, int permitLimit)
    {
        ISharedStore store = context.RequestServices.GetRequiredService<ISharedStore>();
        return RateLimitPartition.Get<string>(key, _ => new SharedWindowLimiter(store, key, permitLimit, RateLimitPolicies.Window));
    }



    // 429 cevabı: Retry-After (saniye) ve her yerdeki gibi BaseResult gövdesi; sonra işlem kaydı.
    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        HttpContext httpContext = context.HttpContext;

        // Girişte takılan denemenin şirket kodu: cevap yazılmadan ÖNCE gövdeden okunur (kayıt o şirkete yazılsın)
        string? companyCode = await LoginRequestPeek.TryReadCompanyCodeAsync(httpContext, cancellationToken);

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            int seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        await httpContext.Response.WriteAsJsonAsync(BaseResult<object>.Fail(RateLimitedMessage), cancellationToken);

        SecurityEventRecorder recorder = httpContext.RequestServices.GetRequiredService<SecurityEventRecorder>();
        await recorder.RecordRateLimitedAsync(httpContext, RateLimitPolicies.Find(httpContext), companyCode);
    }
}