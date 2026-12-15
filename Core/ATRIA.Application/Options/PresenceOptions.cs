namespace ATRIA.Application.Options;

// appsettings'teki "Presence" bölümü. Gizli bilgi değil.
// "Uzakta" süresi artık ŞİRKET AYARI (Company.AwayAfterMinutes, 10-60 dk, rapor ayarları). Buradaki değer sadece
// geliştirme kolaylığı: doluysa bütün şirketler için şirket ayarının YERİNE geçer (testte 15 dakika beklememek için).
// appsettings.Development.json'da 1, appsettings.json'da yok (canlıda her zaman şirket ayarı geçerli).
public class PresenceOptions
{
    public const string SectionName = "Presence";

    public int? AwayAfterMinutesOverride { get; set; }
}