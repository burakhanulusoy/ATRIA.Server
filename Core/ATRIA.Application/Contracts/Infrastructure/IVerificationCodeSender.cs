namespace ATRIA.Application.Contracts.Infrastructure;

// Doğrulama kodunu SMS ile gönderir: "bu numaraya kod gönder, gönderilen kodu bana ver".
// Kodu kim üretirse üretsin (TurkeySMS kendisi üretir, geliştirmedeki LogCodeSender biz üretiriz) sonuçta geri döner;
// kod altyapısı (P3) onu HMAC ile saklar ve doğrulamayı kendi sunucumuzda yapar.
//
// Hangi gönderici çalışacağı ayardan seçilir (Sms:Provider). İleride başlıklı bir sağlayıcıya geçmek
// yeni bir uygulama sınıfı ve ayar değişikliği demektir; bu arayüzü kullanan kod değişmez.
// Kararlar: proje notları, "Profilim P2 kararları (18 Aralık 2026)".
public interface IVerificationCodeSender
{
    // Firma hata verirse ya da bağlantı koparsa exception ATMAZ, başarısız sonuç döner.
    // phoneNumber: +905321234567 biçiminde (kişinin kayıtlı cep telefonu)
    Task<VerificationCodeSendResult> SendAsync(string phoneNumber, CancellationToken cancellationToken = default);
}

public record VerificationCodeSendResult(bool Succeeded, string? Code, string? FailureReason)
{
    public static VerificationCodeSendResult Success(string code) => new(true, code, null);

    public static VerificationCodeSendResult Failure(string reason) => new(false, null, reason);
}