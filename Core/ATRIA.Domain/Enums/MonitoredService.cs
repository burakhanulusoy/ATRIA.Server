namespace ATRIA.Domain.Enums;

// Sistem durumu ekranında izlenen servisler (uygulama sahibi, Y1). Sıra ekrandaki sıradır.
// Veritabanında METİN olarak durur: araya yeni servis eklemek eski kayıtları bozmaz.
public enum MonitoredService
{
    Api = 1,              // Kendi API'miz (Kestrel)
    Database = 2,         // PostgreSQL
    BackgroundJobs = 3,   // Hangfire
    LiveKit = 4,          // Görüntülü toplantı ve arama (Docker ya da Cloud)
    Documents = 5,        // Amazon S3
    Photos = 6,           // Azure Blob
    Email = 7,            // SMTP
    Sms = 8,              // TurkeySMS
    Realtime = 9,         // SignalR
    Redis = 10,           // API'lerin ortak belleği
    OpenAi = 11           // Yapay zekâ
}