using ATRIA.Application.Base;

namespace ATRIA.API.Extensions;

// Handler'dan dönen BaseResult'ı, ErrorType'a bakarak doğru HTTP cevabına çevirir.
// Endpoint'ler sadece "return result.ToHttpResult();" yazar; hangi kodun döneceğine burası karar verir.
public static class ResultExtensions
{
    // "this BaseResult<T> result": extension (genişletme) metodu. BaseResult'ın kendi metodu gibi çağrılır:
    //     result.ToHttpResult()
    // BaseResult'ı değiştirmeden ona yeni bir yetenek ekliyoruz. Application HTTP'yi bilmemeli,
    // bu yüzden HTTP koduna çeviren kod API katmanında duruyor.
    public static IResult ToHttpResult<T>(this BaseResult<T> result)
    {
        // Başarılıysa 200 OK + sonuç.
        if (result.IsSuccessful)
        {
            return Results.Ok(result);
        }

        // Başarısızsa hata türüne göre kod seç. Her durumda gövdede BaseResult gider;
        // Angular her zaman aynı formatı ({ data, errors, isSuccessful }) okur.
        switch (result.ErrorType)
        {
            case ErrorType.NotFound:
                return Results.NotFound(result);                                       // 404

            case ErrorType.Conflict:
                return Results.Conflict(result);                                       // 409

            case ErrorType.Forbidden:
                // Results.Forbid() gövdesiz döner; biz mesajı da göndermek istediğimiz için Json + kod.
                return Results.Json(result, statusCode: StatusCodes.Status403Forbidden);    // 403

            case ErrorType.Unauthorized:
                return Results.Json(result, statusCode: StatusCodes.Status401Unauthorized); // 401

            default:
                // Validation ve Failure (ve tanımadığımız her şey) → 400
                return Results.BadRequest(result);                                     // 400
        }
    }


    // Dosya indiren uçlar için (Excel, PDF): hata varsa normal JSON hata cevabı (400/403/404/409), yoksa dosya.
    // Results.File dosyayı "indirilecek dosya" olarak gönderir (Content-Disposition: attachment; filename=...).
    public static IResult ToFileResult(this BaseResult<ExportFileResult> result)
    {
        if (!result.IsSuccessful)
        {
            return result.ToHttpResult();
        }

        ExportFileResult file = result.Data!;
        return Results.File(file.Content, file.ContentType, file.FileName);
    }
}