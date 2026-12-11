using ATRIA.Application.Constants;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

public class UploadEmployeeDocumentValidator : AbstractValidator<UploadEmployeeDocumentCommand>
{
    public UploadEmployeeDocumentValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Kişi seçilmedi.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Belge türü geçerli değil.");

        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(FileLimits.MaxDocumentSizeBytes).WithMessage("Belge en fazla 20 MB olabilir.");

        RuleFor(x => x.ContentType)
            .Must(type => FileLimits.AllowedDocumentContentTypes.Contains(type)).WithMessage("Belge PDF, JPG veya PNG olmalıdır.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Dosya adı boş.")
            .MaximumLength(255).WithMessage("Dosya adı en fazla 255 karakter olabilir.");

        // Sağlık raporu: geçerlilik bitişi ZORUNLU ve ileri bir tarih olmalı
        RuleFor(x => x.ExpiresOn)
            .NotNull().WithMessage("Sağlık raporunun geçerlilik bitişini girin.")
            .Must(BeInFuture).WithMessage("Geçerlilik bitişi bugünden sonra olmalıdır.")
            .When(x => DocumentTypeRules.HasExpiryDate(x.Type));

        // Diğer türlerde geçerlilik tarihi olmaz
        RuleFor(x => x.ExpiresOn)
            .Null().WithMessage("Bu belge türünde geçerlilik tarihi girilmez.")
            .When(x => !DocumentTypeRules.HasExpiryDate(x.Type));
    }

    private static bool BeInFuture(DateOnly? date)
    {
        return date > DateOnly.FromDateTime(DateTime.UtcNow);
    }
}