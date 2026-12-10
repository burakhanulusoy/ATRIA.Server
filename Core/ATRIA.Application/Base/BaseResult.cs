using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;

namespace ATRIA.Application.Base;

// Her handler'ın döndürdüğü tek tip sonuç. Angular her cevabı aynı formatta alır:
//   { "data": ..., "errors": [...], "isSuccessful": true/false }
// ZenBlog'daki BaseResult'ın aynısı. Eklenen tek şey ErrorType ve onun kısayol metotları.
//
// <T> nedir? Sonucun içinde dönecek verinin tipi. Departman listesi dönüyorsa BaseResult<List<DepartmentDto>>,
// veri dönmüyorsa (silme gibi) BaseResult<object> yazarız. Sınıf bir kere yazılır, her tiple kullanılır.
public class BaseResult<T> : IBaseResult
{
    // Başarılıysa dönen veri. Hatada boş (null) kalır. "T?" = boş olabilir demek.
    public T? Data { get; init; }

    // Hata listesi. Başlangıçta boş bir liste; hata yoksa boş kalır.
    // init: bu alan SADECE nesne oluşturulurken doldurulabilir, sonra değiştirilemez.
    // Neden? Handler bir sonuç ürettikten sonra o sonucun yolda (behavior, endpoint) değiştirilmesini istemiyoruz.
    public IReadOnlyList<Error> Errors { get; init; } = new List<Error>();

    // Sonuç başarılı mı? Ayrı bir bool tutmuyoruz: hata listesi boşsa başarılıdır.
    // Böylece "IsSuccessful = true ama listede hata var" gibi çelişkili bir durum asla oluşamaz.
    public bool IsSuccessful
    {
        get
        {
            return Errors.Count == 0;
        }
    }

    // Hatanın türü (NotFound, Forbidden...). API bu türe bakıp doğru HTTP kodunu döner.
    // [JsonIgnore]: Bu alan Angular'a gönderilen JSON'a YAZILMAZ. Türü zaten HTTP kodu (404, 403) söylüyor;
    // böylece Angular'ın gördüğü cevap ZenBlog'dakiyle birebir aynı kalıyor (data, errors, isSuccessful).
    [JsonIgnore]
    public ErrorType ErrorType { get; init; } = ErrorType.None;


    // =====================================================================================
    // AŞAĞIDAKİ METOTLARIN HEPSİ "static": nesne oluşturmadan doğrudan sınıf adıyla çağrılır.
    //   BaseResult<object>.Success()    ← "new BaseResult<object>()" yazmamıza gerek kalmaz
    // Bunlara "factory (üretici) metot" denir: sonucu doğru şekilde kurup geri verirler.
    // Neden? Her handler'da "new BaseResult { Errors = ..., ErrorType = ... }" diye elle kurarsak
    // birinde ErrorType'ı unuturuz. Factory metotlar sonucu her seferinde aynı ve doğru kurar.
    // =====================================================================================


    // ---------- BAŞARI ----------

    // Veri döndüren başarılı sonuç. Örnek: return BaseResult<List<DepartmentDto>>.Success(departmanlar);
    public static BaseResult<T> Success(T data)
    {
        return new BaseResult<T> { Data = data };
    }

    // Veri döndürmeyen başarılı sonuç (silme, güncelleme). Örnek: return BaseResult<object>.Success();
    public static BaseResult<T> Success()
    {
        return new BaseResult<T>();
    }


    // ---------- GENEL HATA ----------

    // Tek mesajlı hata. "type" verilmezse Failure (400) sayılır (= ErrorType.Failure varsayılan değer).
    // Örnek: return BaseResult<object>.Fail("Departman sadece içinde kimse yokken silinebilir.");
    public static BaseResult<T> Fail(string message, ErrorType type = ErrorType.Failure)
    {
        // Genel hata belirli bir form alanına ait değil, bu yüzden PropertyName boş.
        var errors = new List<Error>();
        errors.Add(new Error(string.Empty, message));

        return new BaseResult<T> { Errors = errors, ErrorType = type };
    }

    // Belirli bir form alanına ait hata. Angular bu hatayı ilgili input'un altında gösterebilir.
    // Örnek: return BaseResult<object>.Fail("Capacity", "Kapasite kişi sayısının altına düşürülemez.");
    public static BaseResult<T> Fail(string propertyName, string message, ErrorType type = ErrorType.Failure)
    {
        var errors = new List<Error>();
        errors.Add(new Error(propertyName, message));

        return new BaseResult<T> { Errors = errors, ErrorType = type };
    }


    // ---------- TÜRE ÖZEL KISAYOLLAR ----------
    // Hepsi yukarıdaki Fail'i çağırıyor, sadece türü kendileri veriyor.
    // Handler'da "Fail(mesaj, ErrorType.NotFound)" yerine "NotFound(mesaj)" yazarız; okuyan niyeti hemen anlar.

    // 404: Kayıt bulunamadı. Örnek: return BaseResult<object>.NotFound("Departman bulunamadı.");
    public static BaseResult<T> NotFound(string message)
    {
        return Fail(message, ErrorType.NotFound);
    }

    // 403: Giriş yapmış ama bu işe yetkisi yok.
    public static BaseResult<T> Forbidden(string message)
    {
        return Fail(message, ErrorType.Forbidden);
    }

    // 409: Çakışma (aynı kata ikinci departman, aynı kullanıcı adı...).
    public static BaseResult<T> Conflict(string message)
    {
        return Fail(message, ErrorType.Conflict);
    }

    // 401: Kim olduğu doğrulanamadı (şifre yanlış...).
    public static BaseResult<T> Unauthorized(string message)
    {
        return Fail(message, ErrorType.Unauthorized);
    }


    // ---------- DIŞ KAYNAKLI HATALARI ÇEVİRME (ZenBlog'dakiler) ----------

    // FluentValidation'ın hatalarını bizim Error formatına çevirir. Tür: Validation (400).
    // Validator birden çok hata döndürebilir (Ad boş, e-posta hatalı...); hepsini listeye ekliyoruz.
    public static BaseResult<T> Fail(IEnumerable<ValidationFailure> failures)
    {
        var errors = new List<Error>();
        foreach (var failure in failures)
        {
            errors.Add(new Error(failure.PropertyName, failure.ErrorMessage));
        }

        return new BaseResult<T> { Errors = errors, ErrorType = ErrorType.Validation };
    }

    // Identity'nin hatalarını (örn. "Şifre en az 8 karakter olmalı") bizim formata çevirir. Tür: Validation (400).
    // Identity hatalarında form alanı adı yok; ZenBlog'daki gibi hata kodunu (PasswordTooShort) PropertyName'e koyuyoruz.
    public static BaseResult<T> Fail(IEnumerable<IdentityError> identityErrors)
    {
        var errors = new List<Error>();
        foreach (var identityError in identityErrors)
        {
            errors.Add(new Error(identityError.Code, identityError.Description));
        }

        return new BaseResult<T> { Errors = errors, ErrorType = ErrorType.Validation };
    }
}