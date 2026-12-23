using ATRIA.Application.Features.MyProfile.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.MyProfile.Validators;

// Yedek kod ekranlarının alan kuralları ("siz" dili).
public class ConfirmBackupCodesCommandValidator : AbstractValidator<ConfirmBackupCodesCommand>
{
    public ConfirmBackupCodesCommandValidator()
    {
        RuleFor(x => x.BatchId).NotEmpty().WithMessage("Kodları yeniden oluşturun.");
    }
}

public class RequestBackupCodeRenewalCommandValidator : AbstractValidator<RequestBackupCodeRenewalCommand>
{
    public RequestBackupCodeRenewalCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Şifrenizi yazın.");
    }
}

public class RenewBackupCodesCommandValidator : AbstractValidator<RenewBackupCodesCommand>
{
    public RenewBackupCodesCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("Telefonunuza gelen kodu yazın.");
    }
}