using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.CompanySettings.Validators;

public class UpdateReportSettingsValidator : AbstractValidator<UpdateReportSettingsCommand>
{
    public UpdateReportSettingsValidator()
    {
        RuleFor(x => x.AwayAfterMinutes)
            .InclusiveBetween(ReportLimits.MinAwayAfterMinutes, ReportLimits.MaxAwayAfterMinutes)
            .WithMessage($"Uzakta sayılma süresi {ReportLimits.MinAwayAfterMinutes} ile {ReportLimits.MaxAwayAfterMinutes} dakika arasında olmalıdır.");

        RuleFor(x => x.ActivityRetentionDays)
            .InclusiveBetween(ReportLimits.MinActivityRetentionDays, ReportLimits.MaxActivityRetentionDays)
            .WithMessage($"Aktiflik kayıtlarının saklama süresi {ReportLimits.MinActivityRetentionDays} ile {ReportLimits.MaxActivityRetentionDays} gün arasında olmalıdır.");

        // (YENİ) Gövdede hiç yoksa 0 gelir ve bu kurala takılır (400)
        RuleFor(x => x.AuditLogRetentionMonths)
            .InclusiveBetween(ReportLimits.MinAuditLogRetentionMonths, ReportLimits.MaxAuditLogRetentionMonths)
            .WithMessage($"İşlem kayıtlarının saklama süresi {ReportLimits.MinAuditLogRetentionMonths} ile {ReportLimits.MaxAuditLogRetentionMonths} ay arasında olmalıdır.");


        RuleFor(x => x.DailySummaryRetentionMonths)
            .InclusiveBetween(ReportLimits.MinDailySummaryRetentionMonths, ReportLimits.MaxDailySummaryRetentionMonths)
            .WithMessage($"Günlük özetlerin saklama süresi {ReportLimits.MinDailySummaryRetentionMonths} ile {ReportLimits.MaxDailySummaryRetentionMonths} ay arasında olmalıdır.");
    }
}