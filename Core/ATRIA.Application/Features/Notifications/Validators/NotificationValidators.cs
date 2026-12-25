using ATRIA.Application.Features.Notifications.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Notifications.Validators;

public class GetNotificationsValidator : AbstractValidator<GetNotificationsQuery>
{
    private const int MaxTake = 50;

    public GetNotificationsValidator()
    {
        RuleFor(x => x.Take)
            .InclusiveBetween(1, MaxTake).WithMessage($"Bir seferde en fazla {MaxTake} bildirim istenebilir.");
    }
}