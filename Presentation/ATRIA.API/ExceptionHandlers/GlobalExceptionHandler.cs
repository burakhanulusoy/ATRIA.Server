using ATRIA.Application.Base;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.API.ExceptionHandlers;

// Uygulamanın herhangi bir yerinde yakalanmamış bir exception fırlarsa buraya düşer.
// Her hatayı BaseResult formatına çevirip uygun HTTP koduyla döner; Angular hep aynı formatı alır.
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    // .NET hata olunca bu metodu çağırır. "true" dönersek "hatayı ben hallettim, cevabı yazdım" demiş oluruz.
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        BaseResult<object> result;
        int statusCode;

        if (exception is ValidationException validationException)
        {
            // 1) VALIDASYON HATASI: ValidationBehavior'ın fırlattığı. Kullanıcının hatası, log gerekmez (behavior zaten logluyor).
            result = BaseResult<object>.Fail(validationException.Errors);
            statusCode = StatusCodes.Status400BadRequest;
        }
        else if (exception is DbUpdateConcurrencyException)
        {
            // 2) (YENİ) EŞZAMANLILIK ÇAKIŞMASI: Kayıt okunduktan sonra başka biri değiştirmiş (xmin tutmadı).
            //    Örnek: iki İK aynı izin talebini aynı anda onayladı; ilki kaydedildi, ikincisi buraya düştü.
            //    Kullanıcının hatası değil, gerçek bir sorun da değil: uyarı olarak loglanır, 409 döner.
            //    DİKKAT: DbUpdateConcurrencyException da bir DbUpdateException; bu yüzden benzersizlik kontrolünden ÖNCE.
            logger.LogWarning(exception, "Eşzamanlılık çakışması: {Path}", httpContext.Request.Path);
            result = BaseResult<object>.Conflict("Bu kayıt siz işlem yaparken başka biri tarafından değiştirildi. Sayfayı yenileyip tekrar deneyin.");
            statusCode = StatusCodes.Status409Conflict;
        }
        else if (IsUniqueViolation(exception))
        {
            // 3) BENZERSİZLİK İHLALİ: Validator'dan geçmiş ama veritabanı reddetmiş (iki kişi aynı anda aynı katı eklemiş gibi).
            logger.LogWarning(exception, "Benzersizlik ihlali: {Path}", httpContext.Request.Path);
            result = BaseResult<object>.Conflict("Bu kayıt zaten var. Sayfayı yenileyip tekrar deneyin.");
            statusCode = StatusCodes.Status409Conflict;
        }
        else
        {
            // 4) BEKLENMEYEN HATA: Gerçek bir sorun. Tüm ayrıntısıyla LOGLA ama kullanıcıya ayrıntı GÖSTERME.
            //    exception.Message içinde tablo adları, SQL, sunucu bilgisi olabilir; saldırgana ipucu vermemek için
            //    kullanıcı sadece genel bir mesaj görür. Ayrıntıyı biz logdan okuruz.
            logger.LogError(exception, "Beklenmeyen hata: {Path}", httpContext.Request.Path);
            result = BaseResult<object>.Fail("Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.");
            statusCode = StatusCodes.Status500InternalServerError;
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(result, cancellationToken);

        return true;
    }

    // Hata, PostgreSQL'in "benzersizlik kuralı ihlal edildi" hatası mı?
    // EF, veritabanı hatalarını DbUpdateException içine sarar; asıl PostgreSQL hatası InnerException'dadır.
    // 23505 (PostgresErrorCodes.UniqueViolation): unique index'e takıldı demek (aynı kat, aynı şirket kodu...).
    private static bool IsUniqueViolation(Exception exception)
    {
        if (exception is DbUpdateException dbUpdateException
            && dbUpdateException.InnerException is PostgresException postgresException)
        {
            return postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
        }

        return false;
    }
}