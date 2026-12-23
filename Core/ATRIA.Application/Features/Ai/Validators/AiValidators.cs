using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.MyProfile.Validators;
using FluentValidation;

namespace ATRIA.Application.Features.Ai.Validators;

// Yapay zekâ ayarlarının alan kuralları ("siz" dili)
public class AddAiApiKeyCommandValidator : AbstractValidator<AddAiApiKeyCommand>
{
    public AddAiApiKeyCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Anahtara bir ad verin.")
            .MaximumLength(60).WithMessage("Ad en fazla 60 karakter olabilir.");

        // Boşluk, satır sonu ve Türkçe karakter anahtarda olmaz: yanlış kopyalanmış demektir
        RuleFor(x => x.ApiKey).NotEmpty().WithMessage("API anahtarını yapıştırın.")
            .Matches(@"^\s*[A-Za-z0-9_.\-]{20,300}\s*$").WithMessage("Bu bir API anahtarına benzemiyor. Baştan sona kopyaladığınızdan emin olun.");

        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Şifrenizi yazın.");
    }
}

public class ActivateAiApiKeyCommandValidator : AbstractValidator<ActivateAiApiKeyCommand>
{
    public ActivateAiApiKeyCommandValidator()
    {
        RuleFor(x => x.Code).SixDigitCode("Telefonunuza gelen kodu yazın.");
    }
}

public class TestAiModelCommandValidator : AbstractValidator<TestAiModelCommand>
{
    public TestAiModelCommandValidator()
    {
        RuleFor(x => x.Job).IsInEnum().WithMessage(AiTexts.UnknownJob);
        RuleFor(x => x.Model).ModelName();
        RuleFor(x => x.InputPrice).PriceRange();
        RuleFor(x => x.OutputPrice).NotNull().WithMessage("Çıkış fiyatını yazın.").When(x => AiModelDefaults.HasOutputPrice(x.Job));
        RuleFor(x => x.OutputPrice!.Value).PriceRange().OverridePropertyName(nameof(TestAiModelCommand.OutputPrice)).When(x => x.OutputPrice is not null);
    }
}

public class ChangeAiModelCommandValidator : AbstractValidator<ChangeAiModelCommand>
{
    public ChangeAiModelCommandValidator()
    {
        RuleFor(x => x.Job).IsInEnum().WithMessage(AiTexts.UnknownJob);
        RuleFor(x => x.Model).ModelName();
        RuleFor(x => x.InputPrice).PriceRange();
        RuleFor(x => x.OutputPrice).NotNull().WithMessage("Çıkış fiyatını yazın.").When(x => AiModelDefaults.HasOutputPrice(x.Job));
        RuleFor(x => x.OutputPrice!.Value).PriceRange().OverridePropertyName(nameof(ChangeAiModelCommand.OutputPrice)).When(x => x.OutputPrice is not null);
    }
}

public class RevertAiModelCommandValidator : AbstractValidator<RevertAiModelCommand>
{
    public RevertAiModelCommandValidator()
    {
        RuleFor(x => x.Job).IsInEnum().WithMessage(AiTexts.UnknownJob);
    }
}

public static class AiValidationRules
{
    public static IRuleBuilderOptions<T, string> ModelName<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Modelin adını yazın.")
            .Matches(@"^\s*[A-Za-z0-9._:\-]{2,100}\s*$").WithMessage("Model adında sadece harf, rakam, nokta ve tire olur.");
    }

    public static IRuleBuilderOptions<T, decimal> PriceRange<T>(this IRuleBuilder<T, decimal> rule)
    {
        return rule
            .GreaterThan(0).WithMessage("Fiyat 0'dan büyük olmalı.")
            .LessThanOrEqualTo(1000).WithMessage("Fiyat en fazla 1.000 dolar olabilir.");
    }
}