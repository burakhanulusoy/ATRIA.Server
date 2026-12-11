using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Extensions;

// Identity işlemleri (rol ekleme, kullanıcı güncelleme...) hata fırlatmaz; IdentityResult döndürür.
// Transaction İÇİNDE BaseResult döndüremeyiz (lambda'nın dönüş tipi Task). Orada bir işlem başarısız olursa
// exception fırlatıyoruz: transaction geri alınır ve GlobalExceptionHandler 500 döner.
// Bu durumlar beklenmeyen hatalardır; beklenen hatalar (e-posta kullanılıyor gibi) transaction'dan ÖNCE kontrol edilir.
public static class IdentityResultExtensions
{
    public static void EnsureSucceeded(this IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        string errors = string.Join(", ", result.Errors.Select(e => e.Description));
        throw new InvalidOperationException($"Kimlik işlemi başarısız: {errors}");
    }
}