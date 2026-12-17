namespace ATRIA.Application.Features.AuditLogs.Helpers;

// İşlem kaydı ekranının dönemi (toplantı kayıtlarıyla aynı kural): boşsa son 30 gün, en fazla 12 ay, Türkiye günleri
public static class AuditLogPeriod
{
    public const int DefaultDays = 30;     // Tarih verilmezse: son 30 gün (bugün dahil)
    public const int MaxMonths = 12;

    // Boş bırakılan tarihleri doldurur: bitiş yoksa bugün, başlangıç yoksa bitişten 30 gün geriye
    public static (DateOnly From, DateOnly To) Resolve(DateOnly? from, DateOnly? to, DateOnly today)
    {
        DateOnly end = to ?? today;
        DateOnly start = from ?? end.AddDays(-(DefaultDays - 1));
        return (start, end);
    }

    // Aralık 12 ayı geçiyor mu? (1 Ocak - 1 Ocak ertesi yıl kabul, bir gün fazlası değil)
    public static bool IsWithinMaxRange(DateOnly from, DateOnly to)
    {
        return to <= from.AddMonths(MaxMonths);
    }
}