using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Auth.Commands;

namespace ATRIA.API.Security;

// Bot doğrulaması (Cloudflare Turnstile, işlem kaydı 5b): token "X-Turnstile-Token" başlığında gelir.
// Sadece giriş yapılmadan kullanılan üç uçta: giriş, Şifremi unuttum (kod gönderme), "Bu işlemi ben yapmadım" onayı.
// Geçmezse handler HİÇ çalışmaz (giriş denemesi sayılmaz, SMS gitmez). Kararlar: proje notları, "Turnstile kararları (19 Aralık 2026)".
public class TurnstileEndpointFilter(ITurnstileVerifier verifier, SecurityEventRecorder recorder) : IEndpointFilter
{
    public const string HeaderName = "X-Turnstile-Token";

    private const string FailedMessage = "Güvenlik doğrulaması yapılamadı. Sayfayı yenileyip tekrar deneyin.";
    private const string UnavailableMessage = "Güvenlik doğrulaması şu an yapılamıyor. Biraz sonra tekrar deneyin.";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        HttpContext httpContext = context.HttpContext;
        string? token = httpContext.Request.Headers[HeaderName].FirstOrDefault();
        string? remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();   // Cloudflare adımından sonra gerçek IP

        TurnstileVerdict verdict = await verifier.VerifyAsync(token, remoteIp, httpContext.RequestAborted);
        if (verdict == TurnstileVerdict.Passed)
        {
            return await next(context);
        }

        // Cloudflare'e ulaşılamadıysa kullanıcının suçu yok: kayda yazılmaz, sadece log'da (doğrulayıcı yazar)
        if (verdict == TurnstileVerdict.Unavailable)
        {
            return BaseResult<object>.Fail(UnavailableMessage).ToHttpResult();
        }

        // Girişte ve Şifremi unuttum'da şirket kodu gövdede: kayıt o şirkete yazılır (müdür "IP durumu"nda görür)
        await recorder.RecordBotCheckFailedAsync(httpContext, FindCompanyCode(context), verdict);
        return BaseResult<object>.Fail(FailedMessage).ToHttpResult();
    }

    // Endpoint filtresi gövde okunduktan SONRA çalışır: şirket kodu komutun kendisinden alınır
    private static string? FindCompanyCode(EndpointFilterInvocationContext context)
    {
        foreach (object? argument in context.Arguments)
        {
            switch (argument)
            {
                case LoginCommand login:
                    return Normalize(login.CompanyCode);
                case RequestPasswordResetCommand passwordReset:
                    return Normalize(passwordReset.CompanyCode);
            }
        }

        return null;
    }

    private static string? Normalize(string? companyCode)
    {
        string? code = companyCode?.Trim().ToUpperInvariant();
        return string.IsNullOrEmpty(code) ? null : code;
    }
}

public static class TurnstileEndpointFilterExtensions
{
    // .RequireTurnstile(): ucu bot doğrulamasına bağlar
    public static RouteHandlerBuilder RequireTurnstile(this RouteHandlerBuilder builder)
    {
        return builder.AddEndpointFilter<TurnstileEndpointFilter>();
    }
}