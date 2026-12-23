using ATRIA.Application.Base;

namespace ATRIA.Application.Features.Support.Results;

// ---------- UYGULAMA SAHİBİ ----------

public class SupportAdminListResult
{
    public SupportAdminSummary Summary { get; set; } = new();
    public PagedResult<SupportAdminItemResult> Tickets { get; set; } = new();
}

// Üstteki kartlar ve sekmelerdeki sayılar (aramadan bağımsız)
public class SupportAdminSummary
{
    public int WaitingForAtriaCount { get; set; }
    public int WaitingForCustomerCount { get; set; }
    public int ResolvedCount { get; set; }                       // Çözülen ve kapanan
    public int UrgentCount { get; set; }                         // Cevap bekleyenler içinde
    public DateTime? OldestWaitingSince { get; set; }            // "En eskisi 1 saattir bekliyor"

    public int OpenedThisMonth { get; set; }
    public int ResolvedOfThisMonth { get; set; }                 // Bu ay açılanlardan çözülenler
    public int? AverageFirstReplyMinutes { get; set; }           // Bu ay; hiç cevap yoksa boş
    public int? PreviousAverageFirstReplyMinutes { get; set; }   // Geçen ay
}

public class SupportAdminItemResult : SupportTicketItemResult
{
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string OpenedByRoleText { get; set; } = string.Empty;   // "Müdür"
    public bool IsVerified { get; set; }                           // false: giriş yapamayan yazdı ("Kimliği doğrulanmadı")
    public DateTime? WaitingSince { get; set; }
}

public class SupportAdminTicketResult : SupportTicketDetailResult
{
    public string OpenedByRoleText { get; set; } = string.Empty;
    public DateTime? WaitingSince { get; set; }
    public int? FirstReplyMinutes { get; set; }
    public string? Device { get; set; }                            // Müşteri göndermediyse boş
    public SupportCompanyResult? Company { get; set; }
    public SupportGuestResult? Guest { get; set; }                 // Giriş yapamayanın talebiyse dolu




}

// Sağdaki şirket kartı: sadece kurulum ve abonelik bilgileri
public class SupportCompanyResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string PlanText { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;         // "Aktif", "Askıya alındı"
    public DateOnly SubscriptionEndDate { get; set; }
    public int SeatCount { get; set; }
    public int UserLimit { get; set; }
    public int OtherTicketCount { get; set; }
}