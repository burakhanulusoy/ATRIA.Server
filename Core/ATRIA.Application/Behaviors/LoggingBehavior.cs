using ATRIA.Application.Base;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ATRIA.Application.Behaviors;

// İsteğin nedenini loglar: hangi komut başarısız oldu (ve hangi türden), hangisi yavaş çalıştı.
// Başarılı ve hızlı istek burada yazılmaz; onun tek satırını API yazar ("GET /api/people 200, 45 ms", LoggingRegistrations).
// Logların nereye gittiğini bu sınıf bilmez (ILogger); hedefler API'de ayarlanır.
public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // DİKKAT: isteğin İÇERİĞİ loglanmaz, sadece adı ("CreateDepartmentCommand").
        // İçerikte şifre, T.C. no, sağlık bilgisi olabilir (KVKK).
        string requestName = typeof(TRequest).Name;

        var stopwatch = Stopwatch.StartNew();
        TResponse response = await next();
        stopwatch.Stop();

        // TResponse'un tipini bilmiyoruz (BaseResult<List<X>>, BaseResult<object>...); IBaseResult bu yüzden var
        if (response is IBaseResult result && !result.IsSuccessful)
        {
            logger.LogInformation("İstek başarısız: {RequestName} ({ErrorType}), {ElapsedMs} ms",
                requestName, result.ErrorType, stopwatch.ElapsedMilliseconds);
        }

        if (stopwatch.ElapsedMilliseconds >= SlowRequest.ThresholdMs)
        {
            logger.LogWarning("Yavaş istek: {RequestName}, {ElapsedMs} ms", requestName, stopwatch.ElapsedMilliseconds);
        }

        return response;
    }
}