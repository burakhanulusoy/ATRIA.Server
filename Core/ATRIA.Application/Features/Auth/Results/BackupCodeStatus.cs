namespace ATRIA.Application.Features.Auth.Results;

// Yedek kodların durumu: girişte (LoginResult) ve hesap ayarlarındaki kartta aynı bilgi.
public record BackupCodeStatus(
    int Total,              // 10
    int Remaining,          // Kullanılmamış kod sayısı
    bool RequiresSetup,     // true → "Yedek kodlarınızı kaydedin" ekranı açılır
    bool IsLow);            // true → "Kodlarınız azaldı" uyarısı (3 ve altı)