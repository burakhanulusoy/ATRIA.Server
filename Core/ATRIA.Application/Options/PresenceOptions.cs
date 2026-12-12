namespace ATRIA.Application.Options;

// appsettings'teki "Presence" bölümü. Gizli bilgi değil; appsettings.json'da durur.
public class PresenceOptions
{
    public const string SectionName = "Presence";

    // Bu kadar dakika hareket olmazsa "Uzakta". Geliştirmede 1 (test kolay olsun), normalde 10.
    public int AwayAfterMinutes { get; set; } = 10;
}