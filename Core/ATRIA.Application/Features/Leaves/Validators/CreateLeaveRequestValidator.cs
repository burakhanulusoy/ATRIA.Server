using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

// Sadece isteğin kendi içindeki kurallar. Veritabanı gerektirenler (bakiye, çakışma) handler'da.
public class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequestCommand>
{
    public CreateLeaveRequestValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("İzin türü geçersiz.");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");

        RuleFor(x => x)
            .Must(x => x.EndDate.DayNumber - x.StartDate.DayNumber < 366)
            .WithMessage("Bir izin talebi en fazla 1 yıl olabilir.");

        // Yıllık ve mazeret: tek takvim yılı içinde (bakiye yıl yıl tutuluyor)
        RuleFor(x => x)
            .Must(x => x.StartDate.Year == x.EndDate.Year)
            .When(x => LeaveRules.HasYearlyLimit(x.Type))
            .WithMessage("Yıllık ve mazeret izni yılı aşamaz. Yıl sonuna denk gelen izni iki ayrı talep olarak açın.");

        // Yarım gün: sadece tek gün, sadece yıllık ve mazeret
        RuleFor(x => x.HalfDay)
            .IsInEnum().When(x => x.HalfDay.HasValue)
            .WithMessage("Yarım gün seçimi geçersiz.");

        RuleFor(x => x.HalfDay)
            .Null().When(x => x.StartDate != x.EndDate)
            .WithMessage("Yarım gün izin sadece tek gün için seçilebilir.");

        RuleFor(x => x.HalfDay)
            .Null().When(x => !LeaveRules.AllowsHalfDay(x.Type))
            .WithMessage("Hastalık izninde yarım gün seçilemez.");

        RuleFor(x => x.Reason)
            .MaximumLength(1000).WithMessage("Açıklama en fazla 1000 karakter olabilir.");
    }
}