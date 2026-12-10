using ATRIA.Application.Base;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ATRIA.Application.Behaviors;

// Her isteğin başlangıcını, bitişini ve süresini loglar. İstek başarısız döndüyse (BaseResult hatalıysa) uyarı yazar.
// Şimdilik loglar Visual Studio'nun Output penceresine ve konsola düşer; Serilog/Elastic'i en sonda bağlayınca
// aynı loglar oraya da gidecek, bu dosyaya dokunmadan.
public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // İsteğin adı: "CreateDepartmentCommand"
        string requestName = typeof(TRequest).Name;

        // DİKKAT: isteğin İÇERİĞİNİ loglamıyoruz, sadece adını. İçerikte şifre, T.C. no, sağlık bilgisi olabilir
        // (KVKK). ZenBlog'da istek içeriği loglanabiliyordu; Atria'da hassas veri olduğu için bilerek yapmıyoruz.
        logger.LogInformation("İstek başladı: {RequestName}", requestName);

        // Süre ölçmeye başla.
        var stopwatch = Stopwatch.StartNew();

        // İsteği bir sonraki adıma gönder ve sonucu bekle.
        TResponse response = await next();

        stopwatch.Stop();

        // Sonuç bir BaseResult ise ve başarısızsa uyarı olarak logla.
        // "is IBaseResult result": "response bir IBaseResult mu? Öyleyse onu 'result' adıyla kullan."
        // TResponse'un tipini bilmiyoruz (BaseResult<List<X>>, BaseResult<object>...); IBaseResult bu yüzden vardı.
        if (response is IBaseResult result && !result.IsSuccessful)
        {
            logger.LogWarning("İstek başarısız: {RequestName} ({ErrorType}), {ElapsedMs} ms",
                requestName, result.ErrorType, stopwatch.ElapsedMilliseconds);
        }
        else
        {
            logger.LogInformation("İstek bitti: {RequestName}, {ElapsedMs} ms",
                requestName, stopwatch.ElapsedMilliseconds);
        }

        return response;
    }
}