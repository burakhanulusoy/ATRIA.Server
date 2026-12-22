namespace ATRIA.Application.Options;

// "SystemHealth" bölümü. Adres kişisel bilgi: Secrets.json'da durur ("SystemHealth:AlertEmail"), appsettings'e YAZILMAZ.
// Boşsa kontroller yine çalışır, sadece uyarı e-postası gitmez (log'a yazılır).
public class SystemHealthOptions
{
    public const string SectionName = "SystemHealth";

    public string? AlertEmail { get; set; }
}