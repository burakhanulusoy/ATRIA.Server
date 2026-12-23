using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir şirkete bir ay için verilen ek yapay zekâ hakkı. Sadece o ay geçerlidir, yeni aya devretmez.
public class AiExtraAllowance : BaseEntity
{
    public Guid CompanyId { get; set; }
    public DateOnly Month { get; set; }        // Ayın ilk günü (Türkiye takvimi)
    public decimal AmountUsd { get; set; }
}





