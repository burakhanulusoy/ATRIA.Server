namespace ATRIA.Domain.Enums;

// Doğrulama kodunun gittiği kanal. Veritabanında metin olarak tutulur.
public enum VerificationChannel
{
    Sms = 1,
    Email = 2       // P7'de eklenecek (telefon değişikliğinin ilk kodu)
}