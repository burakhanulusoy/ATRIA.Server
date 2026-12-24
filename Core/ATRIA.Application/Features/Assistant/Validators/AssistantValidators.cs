using ATRIA.Application.Features.Assistant.Commands;
using ATRIA.Application.Features.Assistant.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Assistant.Validators;

public class AskAssistantCommandValidator : AbstractValidator<AskAssistantCommand>
{
    public AskAssistantCommandValidator()
    {
        RuleFor(x => x.Question)
            .NotNull().WithMessage("Bir soru seç.")
            .IsInEnum().WithMessage("Bu soru tanınmadı.");
    }
}

public class MarkAssistantReadCommandValidator : AbstractValidator<MarkAssistantReadCommand>
{
    public MarkAssistantReadCommandValidator()
    {
        RuleFor(x => x.Sequence)
            .NotNull().WithMessage("Okunan son mesaj belirtilmeli.")
            .GreaterThan(0).WithMessage("Geçersiz mesaj numarası.");
    }
}

public class UpdateAssistantSettingsCommandValidator : AbstractValidator<UpdateAssistantSettingsCommand>
{
    public UpdateAssistantSettingsCommandValidator()
    {
        RuleFor(x => x.IsMuted).NotNull().WithMessage("Sessize alma seçimi belirtilmeli.");
    }
}

public class GetAssistantMessagesQueryValidator : AbstractValidator<GetAssistantMessagesQuery>
{
    public GetAssistantMessagesQueryValidator()
    {
        RuleFor(x => x.Take)
            .InclusiveBetween(1, 100).WithMessage("Bir seferde 1 ile 100 arasında mesaj alınabilir.")
            .When(x => x.Take.HasValue);

        RuleFor(x => x.BeforeSequence)
            .GreaterThan(0).WithMessage("Geçersiz konum.")
            .When(x => x.BeforeSequence.HasValue);
    }
}