using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.CompanySettings.Validators;

public class UpdateCompanySettingsValidator : AbstractValidator<UpdateCompanySettingsCommand>
{
    private const int AllDaysMask = 127;          // Pzt..Paz bayraklarının toplamı (1+2+4+8+16+32+64)

    public UpdateCompanySettingsValidator()
    {
        // Şirket telefonu sabit hat da olabilir: +90 ve 10 hane
        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Telefon zorunludur.")
            .Matches(@"^\+90\d{10}$").WithMessage("Telefon 10 haneli olmalıdır.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Adres zorunludur.")
            .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");

        RuleFor(x => x.WorkEndTime)
            .GreaterThan(x => x.WorkStartTime).WithMessage("Mesai bitişi, başlangıçtan sonra olmalıdır.");

        // En az bir gün seçilmeli ve tanımsız bir bit olmamalı (örneğin 128)
        RuleFor(x => x.WorkDays)
            .Must(days => days != WorkDays.None && ((int)days & ~AllDaysMask) == 0)
            .WithMessage("En az bir çalışma günü seçin.");

        // Öğle arası: ya ikisi de boş (öğle arası yok) ya ikisi de dolu, mesai saatlerinin içinde ve başlangıç < bitiş
        RuleFor(x => x)
            .Must(x => (x.LunchStartTime is null) == (x.LunchEndTime is null))
            .OverridePropertyName("LunchStartTime")
            .WithMessage("Öğle arasının başlangıcı ve bitişi birlikte girilmelidir.");

        RuleFor(x => x.LunchEndTime)
            .GreaterThan(x => x.LunchStartTime)
            .When(x => x.LunchStartTime is not null && x.LunchEndTime is not null)
            .WithMessage("Öğle arası bitişi, başlangıçtan sonra olmalıdır.");

        RuleFor(x => x)
            .Must(x => x.LunchStartTime >= x.WorkStartTime && x.LunchEndTime <= x.WorkEndTime)
            .When(x => x.LunchStartTime is not null && x.LunchEndTime is not null)
            .OverridePropertyName("LunchStartTime")
            .WithMessage("Öğle arası mesai saatlerinin içinde olmalıdır.");

        RuleFor(x => x.DefaultAnnualLeaveDays)
            .InclusiveBetween(14, 60).WithMessage("Varsayılan yıllık izin 14 ile 60 iş günü arasında olmalıdır.");

        RuleFor(x => x.MeetingCapacity)
                      .InclusiveBetween(MeetingLimits.MinCapacity, MeetingLimits.MaxCapacity)
            .WithMessage($"Toplantı kapasitesi {MeetingLimits.MinCapacity} ile {MeetingLimits.MaxCapacity} kişi arasında olmalıdır.");
    }
}