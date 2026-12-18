namespace ATRIA.Infrastructure.Options;

// appsettings'teki "Sms" bölümü. API anahtarı Secrets.json'da (Sms:TurkeySms:ApiKey), geri kalanı gizli değil.
//   appsettings.json:             "Provider": "TurkeySms"
//   appsettings.Development.json: "Provider": "Log"   (gerçek SMS denerken "TurkeySms" yapılır)
public class SmsOptions
{
    public const string SectionName = "Sms";

    public string Provider { get; set; } = string.Empty;      // SmsProviders.Log ya da SmsProviders.TurkeySms
    public TurkeySmsOptions TurkeySms { get; set; } = new();
}

public class TurkeySmsOptions
{
    public string BaseUrl { get; set; } = "https://api.turkeysms.com.tr";
    public string ApiKey { get; set; } = string.Empty;        // Secrets.json; "Yalnızca OTP" yetkili anahtar
    public int TimeoutSeconds { get; set; } = 10;
}

// Sms:Provider'ın alabileceği değerler
public static class SmsProviders
{
    public const string Log = "Log";              // Sadece geliştirme: kod log'a yazılır, SMS gitmez
    public const string TurkeySms = "TurkeySms";  // Gerçek SMS (OTP hizmeti)
}