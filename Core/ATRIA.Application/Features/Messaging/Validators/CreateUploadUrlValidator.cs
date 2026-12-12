using ATRIA.Application.Constants;
using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class CreateUploadUrlValidator : AbstractValidator<CreateUploadUrlCommand>
{
    public CreateUploadUrlValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Dosya adı boş.")
            .MaximumLength(255).WithMessage("Dosya adı en fazla 255 karakter olabilir.");

        RuleFor(x => x.ContentType)
            .Must(ChatFileTypes.IsAllowed).WithMessage("Bu dosya türü gönderilemez. Fotoğraf, PDF, Office belgesi veya ZIP gönderebilirsiniz.");

        // Beyan edilen boyut. Gerçek boyut, mesaj gönderilirken S3'ten okunup tekrar kontrol edilir.
        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(FileLimits.MaxChatAttachmentSizeBytes).WithMessage("Dosya en fazla 100 MB olabilir.");
    }
}