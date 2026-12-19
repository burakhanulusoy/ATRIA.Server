using ATRIA.Application.Constants;
using ATRIA.Application.Features.Companies.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Companies.Validators;

// Kişi sınırının şirketteki kişi sayısının altına inmemesi handler'da (veritabanına bakmak gerekiyor)
public class UpdateSubscriptionCommandValidator : AbstractValidator<UpdateSubscriptionCommand>
{
    public UpdateSubscriptionCommandValidator()
    {
        RuleFor(x => x.Plan)
            .IsInEnum().WithMessage("Geçerli bir paket seçin.");

        RuleFor(x => x.UserLimit)
            .InclusiveBetween(1, 10_000).WithMessage("Kişi sınırı 1 ile 10.000 arasında olmalıdır.");

        RuleFor(x => x.SubscriptionEndDate)
            .Must(date => date > AppTimeZone.TodayInTurkey()).WithMessage("Bitiş tarihi bugünden sonra olmalıdır.");
    }
}