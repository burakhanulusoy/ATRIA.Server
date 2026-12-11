using ATRIA.Application.Features.CompanySettings.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.CompanySettings.Validators;

public class UpdateLeaveSettingsValidator : AbstractValidator<UpdateLeaveSettingsCommand>
{
    public UpdateLeaveSettingsValidator()
    {
        RuleFor(x => x.DefaultAnnualLeaveDays)
            .InclusiveBetween(14, 60).WithMessage("Varsayılan yıllık izin 14 ile 60 iş günü arasında olmalıdır.");
    }
}