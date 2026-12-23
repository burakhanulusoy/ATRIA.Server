namespace ATRIA.Application.Features.Auth.Results;

// "Hesabınızı güvenliğe alalım mı?" sayfasının bilgisi (onaylı SecureAccount1 tasarımı). Zamanlar UTC.
public record SecureAccountPreviewResult(
    string EventTitle,        // "Şifreniz değiştirildi"
    DateTime? OccurredAt,
    string DeviceText,        // "Chrome · Windows" ya da "Bilinmiyor"
    string IpAddressText,     // "203.0.113.47"
    string PersonName,        // "Ahmet Yılmaz"
    string CompanyName,       // "ABC Yazılım A.Ş."
    DateTime ExpiresAt);      // "Bu bağlantı 25 Aralık 2026'ya kadar geçerlidir"

// "Hesabınız güvenliğe alındı" sayfası (SecureAccount2): İK ile görüşürken söylenecek bildirim numarası
// IsManager: müdürde "Bundan sonra" adımları farklı (hesabı İK değil Atria açar)
public record SecureAccountResult(string ReportNumber, DateTime SecuredAt, bool IsManager);   // "K-2026-018502"