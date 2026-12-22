namespace ATRIA.Domain.Enums;

// Bir servis kontrolünün sonucu
public enum ServiceHealthStatus
{
    Healthy = 1,    // Çalışıyor
    Slow = 2,       // Cevap verdi ama eşikten geç (SystemHealthRules)
    Down = 3,       // Cevap vermedi, hata döndü ya da 10 saniyeyi geçti
    Disabled = 4    // Bilerek kapalı: geliştirmede SMS (Sms:Provider "Log")
}