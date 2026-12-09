using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;

namespace ATRIA.Application.Base;

// Her handler'ın döndürdüğü tek tip sonuç. Angular her cevabı aynı formatta alır:
//   { "data": ..., "errors": [...], "isSuccessful": true/false }
// ZenBlog'daki BaseResult'ın aynısı. Eklenen tek şey ErrorType ve onun kısayol metotları.
public class BaseResult<T> : IBaseResult
{
    // Başarılıysa dönen veri. Hatada boş.
    public T? Data { get; init; }

    // Hata listesi. Boşsa sonuç başarılıdır. [] = boş liste (C# 12 koleksiyon ifadesi, "new List<Error>()" ile aynı).
    public IReadOnlyList<Error> Errors { get; init; } = [];

    // Hata yoksa başarılı. Ayrı bir bool tutmuyoruz; tek bilgi kaynağı Errors listesi (ZenBlog'daki gibi).
    public bool IsSuccessful => Errors.Count == 0;

    // Hatanın türü. [JsonIgnore]: Angular'a gönderilmez. Tür bilgisini zaten HTTP durum kodu (404, 403...) taşıyor;
    // böylece cevabın JSON formatı ZenBlog'dakiyle birebir aynı kalır.
    [JsonIgnore]
    public ErrorType ErrorType { get; init; } = ErrorType.None;

    // init: sadece oluşturulurken atanabilir, sonra değiştirilemez. Sonuç bir kez üretilir, yolda değişmez.

    // ---------- BAŞARI ----------

    public static BaseResult<T> Success(T data) => new() { Data = data };

    // Veri döndürmeyen işlemler için (silme, güncelleme). ZenBlog'daki BaseResult<object>.Success() kullanımı.
    public static BaseResult<T> Success() => new();

    // ---------- GENEL HATA ----------

    // Tek mesajlı hata. Türü verilmezse Failure (400) sayılır.
    // Örnek: BaseResult<object>.Fail("Departman sadece içinde kimse yokken silinebilir.")
    public static BaseResult<T> Fail(string message, ErrorType type = ErrorType.Failure)
        => new() { Errors = [new Error(string.Empty, message)], ErrorType = type };

    // Belirli bir form alanına ait hata. Angular hatayı ilgili input'un altında gösterebilir.
    // Örnek: BaseResult<object>.Fail("Capacity", "Kapasite kişi sayısının altına düşürülemez.")
    public static BaseResult<T> Fail(string propertyName, string message, ErrorType type = ErrorType.Failure)
        => new() { Errors = [new Error(propertyName, message)], ErrorType = type };

    // ---------- TÜRE ÖZEL KISAYOLLAR (okunurluk için) ----------
    // "Fail(mesaj, ErrorType.NotFound)" yerine "NotFound(mesaj)" yazarız; handler'ı okuyan niyeti hemen anlar.

    public static BaseResult<T> NotFound(string message) => Fail(message, ErrorType.NotFound);
    public static BaseResult<T> Forbidden(string message) => Fail(message, ErrorType.Forbidden);
    public static BaseResult<T> Conflict(string message) => Fail(message, ErrorType.Conflict);
    public static BaseResult<T> Unauthorized(string message) => Fail(message, ErrorType.Unauthorized);

    // ---------- DIŞ KAYNAKLI HATALARI ÇEVİRME (ZenBlog'dakiler) ----------

    // FluentValidation hatalarını bizim formata çevirir. Tür: Validation (400).
    public static BaseResult<T> Fail(IEnumerable<ValidationFailure> failures)
        => new()
        {
            Errors = failures.Select(f => new Error(f.PropertyName, f.ErrorMessage)).ToList(),
            ErrorType = ErrorType.Validation
        };

    // Identity hatalarını (örn. "Şifre en az 8 karakter olmalı") bizim formata çevirir. Tür: Validation (400).
    // Identity'de alan adı yok; ZenBlog'daki gibi hata kodunu (PasswordTooShort) PropertyName'e koyuyoruz.
    public static BaseResult<T> Fail(IEnumerable<IdentityError> identityErrors)
        => new()
        {
            Errors = identityErrors.Select(e => new Error(e.Code, e.Description)).ToList(),
            ErrorType = ErrorType.Validation
        };
}