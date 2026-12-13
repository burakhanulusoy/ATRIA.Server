using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class AdjustLeaveBalanceValidator : AbstractValidator<AdjustLeaveBalanceCommand>
{
    private const decimal MaxDaysPerAdjustment = 30;

    public AdjustLeaveBalanceValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Kişi seçilmedi.");

        // Geçen yıl, bu yıl ya da gelecek yıl (örneğin yıl sonunda ertesi yıla açılış bakiyesi)
        RuleFor(x => x.Year)
            .Must(year => Math.Abs(year - LeaveRules.TodayInTurkey().Year) <= 1)
            .WithMessage("Düzeltme sadece geçen yıl, bu yıl ya da gelecek yıl için yapılabilir.");

        RuleFor(x => x.Days)
            .NotEqual(0).WithMessage("Düzeltme 0 gün olamaz.")
            .InclusiveBetween(-MaxDaysPerAdjustment, MaxDaysPerAdjustment).WithMessage($"Tek düzeltme en fazla ±{MaxDaysPerAdjustment} gün olabilir.")
            .Must(days => days * 2 == Math.Floor(days * 2)).WithMessage("Düzeltme tam ya da yarım gün olmalı (örneğin 1, 1,5, 2).");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Gerekçe zorunludur.")
            .MaximumLength(500).WithMessage("Gerekçe en fazla 500 karakter olabilir.");
    }
}

public class GetLeaveBalanceDetailValidator : AbstractValidator<GetLeaveBalanceDetailQuery>
{
    public GetLeaveBalanceDetailValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Kişi seçilmedi.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl geçersiz.");
    }
}