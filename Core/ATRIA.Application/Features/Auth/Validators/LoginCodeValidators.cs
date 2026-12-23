using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.Auth.Validators;

// Girişin kod adımının alan kuralları.
public class VerifyLoginCodeCommandValidator : AbstractValidator<VerifyLoginCodeCommand>
{
    public VerifyLoginCodeCommandValidator()
    {
        RuleFor(x => x.LoginTicket).NotEmpty().WithMessage(LoginCodeMessages.TicketExpired);
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Gelen kodu yazın.")
            .Matches(@"^\d{6}$").WithMessage("Kod 6 haneli olmalı.");
    }
}

public class SendLoginCodeCommandValidator : AbstractValidator<SendLoginCodeCommand>
{
    public SendLoginCodeCommandValidator()
    {
        RuleFor(x => x.LoginTicket).NotEmpty().WithMessage(LoginCodeMessages.TicketExpired);
        RuleFor(x => x.Channel).IsInEnum().WithMessage("Kodun nereye gönderileceğini seçin.");
    }
}