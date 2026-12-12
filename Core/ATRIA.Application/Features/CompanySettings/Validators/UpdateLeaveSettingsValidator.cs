using ATRIA.Application.Features.CompanySettings.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.CompanySettings.Validators;

public class UpdateLeaveSettingsValidator : AbstractValidator<UpdateLeaveSettingsCommand>
{
    public UpdateLeaveSettingsValidator()
    {
        RuleFor(x => x.DefaultAnnualLeaveDays)
            .InclusiveBetween(14, 60).WithMessage("Varsayılan yıllık izin 14 ile 60 iş günü arasında olmalıdır.");

        // 0 = mazeret izni kapalı
        RuleFor(x => x.ExcuseLeaveDaysPerYear)
            .InclusiveBetween(0, 30).WithMessage("Mazeret izni sınırı 0 ile 30 gün arasında olmalıdır.");
    }
}