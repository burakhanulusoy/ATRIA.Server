using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Şirketin tatil günü. İK tanımlar; izin gün hesabında sayılmaz.
public class CompanyHoliday : CompanyEntity
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;   // "Cumhuriyet Bayramı"
    public bool IsHalfDay { get; set; }                // Arife: öğleden sonra tatil
}