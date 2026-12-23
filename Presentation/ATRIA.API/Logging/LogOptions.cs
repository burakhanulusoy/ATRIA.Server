namespace ATRIA.API.Logging;

// appsettings'teki "Logs" bölümü: hata kaydının yazıldığı yerler. Seviyeler ayrı, "Serilog" bölümünde.
public class LogOptions
{
    public const string SectionName = "Logs";

    // Günlük dosya. Tire ile uzantı arasına tarih girer: atria-20261223.log
    public string FilePath { get; set; } = "logs/atria-.log";

    // Bundan eski dosyalar silinir (KVKK: kayıtlar gerekenden uzun tutulmaz). Seq'in süresi kendi ekranından ayarlanır.
    public int RetainedDays { get; set; } = 30;

    // Boşsa Seq'e yazılmaz. Seq kapalıysa uygulama yavaşlamaz ve durmaz, loglar dosyada kalır.
    public string? SeqUrl { get; set; }

    // Canlıda Seq anahtar isterse Secrets.json'a yazılır (Logs:SeqApiKey); koda ve appsettings'e yazılmaz
    public string? SeqApiKey { get; set; }
}