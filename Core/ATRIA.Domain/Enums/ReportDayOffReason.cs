namespace ATRIA.Domain.Enums;

// Bir gün kişi için neden sayılmıyor? (Bugünün akışı boş döndüğünde sebebi)
public enum ReportDayOffReason
{
    NotWorkDay = 1,   // Şirketin çalışma günü değil (hafta sonu)
    Holiday = 2,      // Şirketin tatili (tam gün ya da arifede öğleden sonra mesai yoksa)
    OnLeave = 3       // Kişi o gün onaylı izinde
}