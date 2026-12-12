using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

public class LeaveRequest : CompanyEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }          // Dahil: 10-14 Aralık = 10, 11, 12, 13, 14
    public HalfDayPart? HalfDay { get; set; }      // Doluysa tek günlük yarım gün izni

    // Talep anında hesaplanan iş günü (hafta sonu ve şirket tatilleri hariç). Örn. 4,5
    public decimal Days { get; set; }

    public string? Reason { get; set; }            // Çalışanın açıklaması
    public LeaveStatus Status { get; set; }

    // İsteğe bağlı belge (rapor, mazeret belgesi). Dosya S3'te.
    public string? DocumentStorageKey { get; set; }
    public string? DocumentFileName { get; set; }
    public string? DocumentContentType { get; set; }

    public ICollection<LeaveRequestHistory> History { get; set; } = [];
}