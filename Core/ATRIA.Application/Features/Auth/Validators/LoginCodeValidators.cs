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

public class LoginWithBackupCodeCommandValidator : AbstractValidator<LoginWithBackupCodeCommand>
{
    public LoginWithBackupCodeCommandValidator()
    {
        RuleFor(x => x.LoginTicket).NotEmpty().WithMessage(LoginCodeMessages.TicketExpired);
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Yedek kodunuzu yazın.")
            .Matches(@"^\s*[A-Za-z0-9]{4}[- ]?[A-Za-z0-9]{4}\s*$").WithMessage("Yedek kod 8 karakter olmalı, örneğin ABCD-2345.");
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