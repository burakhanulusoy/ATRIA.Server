using ATRIA.Application.Features.Messaging.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class GetMessagesValidator : AbstractValidator<GetMessagesQuery>
{
    public GetMessagesValidator()
    {
        RuleFor(x => x.Take)
            .InclusiveBetween(1, 100).WithMessage("Bir seferde 1 ile 100 arasında mesaj alınabilir.")
            .When(x => x.Take.HasValue);

        RuleFor(x => x.BeforeSequence)
            .GreaterThan(0).WithMessage("Geçersiz konum.")
            .When(x => x.BeforeSequence.HasValue);
    }
}