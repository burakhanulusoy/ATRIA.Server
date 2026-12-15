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


    // "Bugün" Türkiye saatine göre. UTC kullanılsaydı gece 00:00-03:00 arasında hâlâ dünü gösterirdi.
    // (İzinlerdeki LeaveRules.TodayInTurkey ile aynı hesap; yeni modüller bunu kullanır.)
    public static DateOnly TodayInTurkey()
    {
        return DateOnly.FromDateTime(ToTurkeyTime(DateTime.UtcNow));
    }


    // Türkiye'de o günün başladığı an (00:00), UTC olarak. Tarih aralığı filtreleri bununla kurulur:
    // 1-14 Aralık = [1 Aralık 00:00, 15 Aralık 00:00), ikisi de Türkiye saatiyle.
    public static DateTime TurkeyDayStartUtc(DateOnly date)
    {
        return TurkeyTimeToUtc(date, TimeOnly.MinValue);
    }

    // Türkiye'deki bir gün ve saat (örneğin 15 Aralık 09:00), UTC olarak. Mesai başlangıç ve bitişi bununla çevrilir.
    public static DateTime TurkeyTimeToUtc(DateOnly date, TimeOnly time)
    {
        DateTime local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, Turkey);
    }
}