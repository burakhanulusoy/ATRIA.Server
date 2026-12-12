using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class UploadLeaveDocumentValidator : AbstractValidator<UploadLeaveDocumentCommand>
{
    public UploadLeaveDocumentValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Dosya adı boş.")
            .MaximumLength(255).WithMessage("Dosya adı en fazla 255 karakter olabilir.");

        RuleFor(x => x.ContentType)
            .Must(LeaveRules.IsAllowedDocumentType).WithMessage("Belge PDF, JPG ya da PNG olmalıdır.");

        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(LeaveRules.MaxDocumentSizeBytes).WithMessage("Belge en fazla 10 MB olabilir.");
    }
}