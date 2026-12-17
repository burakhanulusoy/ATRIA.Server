using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.CompanySettings.Helpers;

// Varsayılan yıllık izin ve resmî tatil seçeneği iki uçtan değişebiliyor (şirket bilgileri ve izin ayarları).
// İkisi de değişikliği aynı satırlarla yazsın diye tek yerde.
public static class CompanyLeaveDefaultsChanges
{
    public static void Track(AuditChangeList changes, Company company, int defaultAnnualLeaveDays, bool autoAddPublicHolidays)
    {
        changes.Track("Varsayılan yıllık izin",
            AuditValueFormat.Days(company.DefaultAnnualLeaveDays), AuditValueFormat.Days(defaultAnnualLeaveDays));
        changes.Track("Resmî tatilleri otomatik ekle",
            AuditValueFormat.OnOff(company.AutoAddPublicHolidays), AuditValueFormat.OnOff(autoAddPublicHolidays));
    }
}