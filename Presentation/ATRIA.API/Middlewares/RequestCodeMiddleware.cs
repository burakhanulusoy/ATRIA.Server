using System.Security.Cryptography;

namespace ATRIA.API.Middlewares;

// Her isteğe kısa bir kod verir: "7F3A21B9". Kod o isteğin bütün log satırlarında (RequestLogEnricher), cevabın X-Request-Id
// başlığında ve 500 hatasının mesajında (GlobalExceptionHandler) aynıdır: kullanıcı kodu söyler, hata Seq'te bulunur.
// Kodu her zaman sunucu üretir; istemcinin gönderdiği bir değer loga alınmaz.
public class RequestCodeMiddleware(RequestDelegate next)
{
    private const string HeaderName = "X-Request-Id";
    private const int CodeLength = 8;

    public async Task InvokeAsync(HttpContext context)
    {
        context.TraceIdentifier = RandomNumberGenerator.GetHexString(CodeLength);

        // OnStarting: hata yakalayıcı cevabı baştan yazarken başlıkları siler; başlık en son anda eklenir
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = context.TraceIdentifier;
            return Task.CompletedTask;
        });

        await next(context);
    }
}