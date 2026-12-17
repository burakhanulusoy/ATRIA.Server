using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Commands;

// Müdür ve İK: rapor ayarları. Süre kısaltılırsa eski kayıtlar o gecenin temizliğinde silinir (Raporlar 2. adım).
public record UpdateReportSettingsCommand(
    int AwayAfterMinutes,              // Bu kadar dakika hareket yoksa "Uzakta"
    int ActivityRetentionDays,         // Ham aktiflik kayıtları kaç gün tutulur
        int DailySummaryRetentionMonths,   // Günlük özetler kaç ay tutulur
    int AuditLogRetentionMonths)       // (YENİ) İşlem kayıtları kaç ay tutulur
    : IRequest<BaseResult<bool>>;