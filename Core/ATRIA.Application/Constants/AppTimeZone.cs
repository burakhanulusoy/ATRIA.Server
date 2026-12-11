namespace ATRIA.Application.Constants;

// Veritabanında bütün zamanlar UTC. Kullanıcıya giden DOSYALARDA (Excel, PDF) yerel saat yazılır.
// (Ekranlarda bu çeviriyi Angular, tarayıcının saat dilimiyle kendisi yapacak.)
// Şimdilik bütün şirketler Türkiye saatinde; ileride şirket ayarlarına saat dilimi eklenebilir.
public static class AppTimeZone
{
    // "Europe/Istanbul": .NET 6'dan beri Windows'ta da bu adla bulunur
    private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static DateTime ToTurkeyTime(DateTime utcTime)
    {
        // Kind'i UTC olarak işaretle (veritabanından zaten UTC gelir; garanti olsun)
        DateTime utc = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Turkey);
    }
}