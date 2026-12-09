namespace ATRIA.Application.Base;

// Hatanın türü. API'deki endpoint bu türe bakıp doğru HTTP durum kodunu döner.
// ZenBlog'da her hata 400 dönüyordu; "bulunamadı" da "yetkin yok" da aynı görünüyordu.
public enum ErrorType
{
    None = 0,          // Hata yok (başarılı sonuç). Burada 0 bilerek "yok" anlamında.
    Validation = 1,    // 400: Form alanları hatalı (FluentValidation, Identity şifre kuralları)
    Failure = 2,       // 400: İş kuralı ihlali. Örnek: "Bu tarihlerde zaten bir izin talebin var."
    NotFound = 3,      // 404: Kayıt bulunamadı. Örnek: olmayan bir departman Id'si
    Forbidden = 4,     // 403: Giriş yapmış ama yetkisi yok. Örnek: çalışan, başkasının iznini onaylamaya çalışıyor
    Conflict = 5,      // 409: Çakışma. Örnek: aynı kata ikinci departman, aynı kullanıcı adı
    Unauthorized = 6   // 401: Kim olduğu doğrulanamadı. Örnek: şifre yanlış
}