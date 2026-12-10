using FluentValidation;
using MediatR;

namespace ATRIA.Application.Behaviors;

// Her istek handler'a gitmeden ÖNCE o isteğin validator'ını çalıştırır.
// Hata varsa handler HİÇ çalışmaz; ValidationException fırlatılır, API'deki hata middleware'i bunu yakalayıp
// BaseResult formatında 400 olarak döner (o middleware'i API adımında yazacağız).
//
// <TRequest, TResponse>: her tip istek için çalışır. TRequest = CreateDepartmentCommand gibi,
// TResponse = BaseResult<object> gibi. "where TRequest : notnull" = istek null olamaz.
//
// IEnumerable<IValidator<TRequest>> validators: DI bu isteğe ait BÜTÜN validator'ları liste olarak verir.
// Çoğu istekte bir tane, bazılarında hiç yok (o zaman liste boş gelir).
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    // next: "zincirdeki bir sonraki adım" (başka bir behavior ya da handler). next() çağırmak = isteği ileri gönder.
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Bu isteğin validator'ı yoksa kontrol edecek bir şey yok, doğrudan devam et.
        if (!validators.Any())
        {
            return await next();
        }

        // Validator'a "neyi kontrol edeceğini" veren paket.
        var context = new ValidationContext<TRequest>(request);

        // Bütün validator'ları AYNI ANDA çalıştır ve hepsinin bitmesini bekle (Task.WhenAll).
        // Async kullanıyoruz çünkü bazı kurallar veritabanına bakacak ("bu kat dolu mu?" gibi).
        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        // Bütün validator'ların hatalarını tek listede topla.
        var failures = validationResults
            .SelectMany(result => result.Errors)
            .Where(failure => failure != null)
            .ToList();

        // Hata varsa dur: handler'a gitme, exception fırlat.
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        // Hata yoksa isteği bir sonraki adıma (handler'a) gönder.
        return await next();
    }
}