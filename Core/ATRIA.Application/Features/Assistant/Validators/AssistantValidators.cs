using ATRIA.Application.Features.Assistant.Commands;
using ATRIA.Application.Features.Assistant.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Assistant.Validators;

public class AskAssistantCommandValidator : AbstractValidator<AskAssistantCommand>
{
    public const int MaxTextLength = 4000;

    public AskAssistantCommandValidator()
    {
        RuleFor(x => x.Question).IsInEnum().WithMessage("Bu soru tanınmadı.");

        RuleFor(x => x.Text)
                        .NotEmpty().WithMessage("Bir şey yaz ya da hazır bir soru seç.")
            .MaximumLength(MaxTextLength).WithMessage("Yazı en fazla 4.000 karakter olabilir.")
            .When(x => x.Question is null);

        RuleFor(x => x.Text)
            .Null().WithMessage("Hazır soru ile yazılan soru birlikte gönderilemez.")
            .When(x => x.Question is not null);
    }
}


public class RateAssistantAnswerCommandValidator : AbstractValidator<RateAssistantAnswerCommand>
{
    public RateAssistantAnswerCommandValidator()
    {
        RuleFor(x => x.Rating)
            .NotNull().WithMessage("Beğendiğini ya da beğenmediğini seç.")
            .IsInEnum().WithMessage("Bu oy tanınmadı.");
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