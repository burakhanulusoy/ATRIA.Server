namespace ATRIA.Domain.Enums;

// Raporun günlük dökümünde günün türü. Grafik sadece WorkDay, HalfDayHoliday ve HalfDayLeave günlerini çubuk çizer.
public enum ReportDayKind
{
    WorkDay = 1,          // Tam iş günü
    NotWorkDay = 2,       // Şirketin çalışma günü değil (hafta sonu)
    Holiday = 3,          // Tam gün tatil
    HalfDayHoliday = 4,   // Arife: mesai 13:00'te biter
    OnLeave = 5,          // Tam gün onaylı izin
    HalfDayLeave = 6,     // Yarım gün onaylı izin
    NoData = 7            // Kayıt yok: modül açılmadan ya da işe başlamadan önce, saklama süresinden eski (0 değil)
}