namespace ATRIA.Application.Features.Leaves.Results;

// Bakiye ayrıntısı: hesap + hesabı oluşturan kayıtlar ("bu sayı nereden geldi?" sorusunun cevabı)
public class LeaveBalanceDetailResult
{
    public LeaveBalanceResult Balance { get; set; } = null!;
    public List<LeaveBalanceAdjustmentResult> Adjustments { get; set; } = [];             // O yılın düzeltmeleri, en yeni üstte
    public List<LeaveEntitlementChangeResult> EntitlementChanges { get; set; } = [];      // Bütün hak değişiklikleri, en yeni üstte
}

public class LeaveBalanceAdjustmentResult
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public decimal Days { get; set; }                 // +3 / -1
    public string Reason { get; set; } = string.Empty;
    public string AdjustedByName { get; set; } = string.Empty;
    public string AdjustedByRoleName { get; set; } = string.Empty;   // Türkçe: "İnsan Kaynakları"
    public DateTime CreatedAt { get; set; }           // UTC
}

public class LeaveEntitlementChangeResult
{
    public Guid Id { get; set; }
    public int OldDays { get; set; }
    public int NewDays { get; set; }
    public int EffectiveYear { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ChangedByName { get; set; } = string.Empty;
    public string ChangedByRoleName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }           // UTC
}