namespace ATRIA.Application.Base;

// Tipi ne olursa olsun (BaseResult<List<X>>, BaseResult<object>...) her sonucun ortak yüzü.
// LoggingBehavior gibi yerler, sonucun içindeki T'yi bilmeden "başarılı mı, hata türü ne?" diye sorabilsin diye var.
// ZenBlog'daki IBaseResult'ın aynısı; sadece ErrorType eklendi.
public interface IBaseResult
{
    bool IsSuccessful { get; }
    IReadOnlyList<Error> Errors { get; }
    ErrorType ErrorType { get; }
}