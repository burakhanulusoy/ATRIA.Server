using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// İK'nın yıllık izin bakiyesine gerekçeli düzeltmesi. Örn. +3 (geçen yıldan devir), -1 (hatalı kayıt)
public class LeaveBalanceAdjustment : CompanyEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int Year { get; set; }                  // Hangi yılın bakiyesi
    public decimal Days { get; set; }              // Artı ya da eksi
    public string Reason { get; set; } = string.Empty;

    public Guid AdjustedById { get; set; }
    public AppUser AdjustedBy { get; set; } = null!;

    // (YENİ) Düzeltmeyi yapanın o anki adı ve rolü (geçmiş değişmez kuralı; rol anahtarı: "HumanResources")
    public string AdjustedByName { get; set; } = string.Empty;
    public string AdjustedByRole { get; set; } = string.Empty;

}