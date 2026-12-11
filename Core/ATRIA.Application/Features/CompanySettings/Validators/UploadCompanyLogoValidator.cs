using ATRIA.Application.Constants;
using ATRIA.Application.Features.CompanySettings.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.CompanySettings.Validators;

public class UploadCompanyLogoValidator : AbstractValidator<UploadCompanyLogoCommand>
{
    public UploadCompanyLogoValidator()
    {
        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(FileLimits.MaxImageSizeBytes).WithMessage("Logo en fazla 10 MB olabilir.");

        RuleFor(x => x.ContentType)
            .Must(type => FileLimits.AllowedLogoContentTypes.Contains(type)).WithMessage("Logo PNG, JPG veya SVG olmalıdır.");
    }
}