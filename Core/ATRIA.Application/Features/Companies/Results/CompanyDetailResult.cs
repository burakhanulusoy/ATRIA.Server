using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Companies.Results;

// GET /api/admin/companies/{id}: düzenleme, abonelik ve askıya alma pencereleri için.
// Sadece kurulum ve abonelik bilgileri; şirketin içeriği (mesaj, toplantı, belge, rapor) YOK.
public class CompanyDetailResult
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Kimlik (PUT /companies/{id})
    public string Name { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string TaxOffice { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    // Abonelik (PUT /companies/{id}/subscription)
    public SubscriptionPlan Plan { get; set; }
    public string PlanText { get; set; } = string.Empty;
    public DateOnly SubscriptionEndDate { get; set; }
    public int UserLimit { get; set; }
    public int SeatCount { get; set; }                     // Kişi sınırı bunun altına indirilemez

    // Durum
    public CompanyStatus Status { get; set; }
    public CompanyDisplayStatus DisplayStatus { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public int DaysLeft { get; set; }
    public DateOnly? SuspendsOn { get; set; }              // Bitiyor ya da ek sürede: askıya alınacağı gün
    public CompanySuspensionResult? Suspension { get; set; }   // Askıdaysa

    public CompanyManagerResult? Manager { get; set; }
    public bool CanResendManagerCredentials { get; set; }  // Şirket Kurulumda ve müdür ilk girişini bekliyor
}

public class CompanySuspensionResult
{
    public CompanySuspensionReason Reason { get; set; }
    public string ReasonText { get; set; } = string.Empty;
    public string? Note { get; set; }                      // Sadece uygulama sahibi görür (şirketin işlem kaydına yazılmaz)
    public DateTime SuspendedAt { get; set; }
}

public class CompanyManagerResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? LoginName { get; set; }
    public string Email { get; set; } = string.Empty;
    public AccountStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;   // "İlk giriş bekleniyor"
    public DateTime? LastLoginAt { get; set; }
}