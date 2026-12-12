using ATRIA.Application.Features.Leaves.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class GetLeaveDaysValidator : AbstractValidator<GetLeaveDaysQuery>
{
    public GetLeaveDaysValidator()
    {
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");

        // Bir talep en fazla 1 yıl sürebilir (yanlışlıkla 2027 yerine 2072 yazılmasın)
        RuleFor(x => x)
            .Must(x => x.EndDate.DayNumber - x.StartDate.DayNumber < 366)
            .WithMessage("Bir izin talebi en fazla 1 yıl olabilir.");

        // Yarım gün sadece tek günlük izinde
        RuleFor(x => x.HalfDay)
            .Null().When(x => x.StartDate != x.EndDate)
            .WithMessage("Yarım gün izin sadece tek gün için seçilebilir.");
    }
}