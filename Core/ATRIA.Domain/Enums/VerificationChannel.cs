namespace ATRIA.Domain.Enums;

// Doğrulama kodunun gittiği kanal. Veritabanında metin olarak tutulur.
public enum VerificationChannel
{
    Sms = 1,
    Email = 2       // P6 yeni adres kodu, P7 telefon değişikliğinin ilk kodu
}