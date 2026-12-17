using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.CompanySettings.Results;

// "Şirket bilgileri" sayfasının bütün bölümleri
public class CompanySettingsResult
{
    // --- Şirket kimliği (salt okunur) ---
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string TaxOffice { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;

    // --- Logo ve iletişim ---
    public string? LogoUrl { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    // --- Mesai saatleri ---
    public TimeOnly WorkStartTime { get; set; }
    public TimeOnly WorkEndTime { get; set; }
    public WorkDays WorkDays { get; set; }        // Bayrak: Pzt=1, Sal=2, Çar=4 ... Paz=64. Pzt-Cum = 31
    public TimeOnly? LunchStartTime { get; set; } // Öğle arası (ikisi de boşsa yok); raporlarda mesaiden düşülür
    public TimeOnly? LunchEndTime { get; set; }

    // --- İzin ayarları ---
    public int DefaultAnnualLeaveDays { get; set; }
    public bool AutoAddPublicHolidays { get; set; }

    public int ExcuseLeaveDaysPerYear { get; set; }    // Mazeret izni yıllık üst sınırı (gün)
    public int MaxPendingLeaveRequests { get; set; }   // Aynı anda en fazla kaç bekleyen talep


    // --- Rapor ayarları (müdür ve İK düzenler; CanEditLeaveSettings ile aynı kişiler) ---
    public int AwayAfterMinutes { get; set; }              // Bu kadar dakika hareket yoksa "Uzakta"
    public int ActivityRetentionDays { get; set; }         // Ham aktiflik kayıtları (gün)
    public int DailySummaryRetentionMonths { get; set; }   // Günlük özetler (ay)
    public int AuditLogRetentionMonths { get; set; }       // (YENİ) İşlem kayıtları (ay)

    // --- Toplantılar ---
    public int MeetingCapacity { get; set; }

    // --- Abonelik (salt okunur) ---
    public SubscriptionPlan Plan { get; set; }
    public CompanyStatus Status { get; set; }
    public DateOnly SubscriptionEndDate { get; set; }
    public int UserLimit { get; set; }
    public int UsedSeats { get; set; }            // "25 kişi, 17'si kullanılıyor"

    // --- Yetki (Angular, alanları buna göre açar/kilitler) ---
    public bool CanEditCompany { get; set; }      // Müdür: iletişim, logo, mesai, toplantı
    public bool CanEditLeaveSettings { get; set; } // Müdür ve İK
}