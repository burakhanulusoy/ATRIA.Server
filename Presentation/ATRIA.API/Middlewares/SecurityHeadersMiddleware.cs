using Microsoft.Extensions.Primitives;

namespace ATRIA.API.Middlewares;

// Her cevaba tarayıcının güvenlik başlıklarını ekler:
//   X-Content-Type-Options: dosyayı söylenen türden başka bir şey gibi çalıştırma
//   Content-Security-Policy ve X-Frame-Options: sayfalar başka bir sitenin içinde (iframe) açılamaz, sahte sitede düğmeye bastırılamaz
//   Referrer-Policy: başka siteye geçerken adresimiz gitmez (adreste tek kullanımlık bilet olabilir)
//   Cache-Control: API cevapları (kişisel bilgiler) tarayıcıda saklanmaz
// HSTS canlıya alırken eklenecek: geliştirmede tarayıcıyı https'e kilitler.
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // OnStarting: hata yakalayıcı cevabı baştan yazarken başlıkları siler; başlıklar en son anda eklenir
        context.Response.OnStarting(() =>
        {
            IHeaderDictionary headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";

            // Hangfire paneli gibi kendi kuralını yazan sayfanınki bozulmaz
            if (StringValues.IsNullOrEmpty(headers.ContentSecurityPolicy))
            {
                headers.ContentSecurityPolicy = "frame-ancestors 'none'";
            }

            if (context.Request.Path.StartsWithSegments("/api") && StringValues.IsNullOrEmpty(headers.CacheControl))
            {
                headers.CacheControl = "no-store";
            }

            return Task.CompletedTask;
        });

        await next(context);
    }
}