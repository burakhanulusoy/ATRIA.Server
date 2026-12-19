namespace ATRIA.Domain.Enums;

// Şirket neden askıya alındı? İlk üçünü uygulama sahibi seçer, sonuncusunu gece işi yazar.
// Veritabanında metin olarak durur ("PaymentMissing").
public enum CompanySuspensionReason
{
    PaymentMissing = 1,        // Ödeme yapılmadı
    CompanyRequest = 2,        // Şirketin isteği
    Other = 3,                 // Diğer (not zorunlu)
    SubscriptionExpired = 4    // Abonelik süresi doldu: ek süre bitince gece işi otomatik askıya alır
}