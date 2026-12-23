using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Gönderilmiş harcama uyarısı: aynı uyarı aynı dönemde ikinci kez gitmesin.
// Sınır değişirse (ek hak verildi) yeni sınır için uyarılar baştan gider.
public class AiLimitAlert : BaseEntity
{
    public Guid? CompanyId { get; set; }       // Toplam sınır uyarısında boş
    public AiLimitAlertKind Kind { get; set; }
    public DateOnly Period { get; set; }       // Ayın ilk günü; "birden arttı" uyarısında o gün
    public decimal LimitUsd { get; set; }
}