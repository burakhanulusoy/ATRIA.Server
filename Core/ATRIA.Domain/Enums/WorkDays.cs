namespace ATRIA.Domain.Enums;

/// <summary>
/// Şirketin çalışma günleri. [Flags] sayesinde birden çok gün TEK bir sayıda tutulur.
/// Örnek: Pzt-Cum = Monday | Tuesday | Wednesday | Thursday | Friday = 31.
/// Raporlar sadece bu günleri ve mesai saatlerini sayar.
/// </summary>
[Flags]
public enum WorkDays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,

    /// <summary>Hafta içi kısayolu (Pzt-Cum). Yeni şirketlerin varsayılanı.</summary>
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday
}