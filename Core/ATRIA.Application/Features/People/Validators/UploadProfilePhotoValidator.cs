using ATRIA.Application.Constants;
using ATRIA.Application.Features.People.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

// İlk kontrol: beyan edilen boyut ve tür. İçeriğin gerçekten resim olduğu handler'da (dosya imzası) kontrol edilir.
public class UploadProfilePhotoValidator : AbstractValidator<UploadProfilePhotoCommand>
{
    public UploadProfilePhotoValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("Kişi seçilmedi.");

        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(FileLimits.MaxImageSizeBytes).WithMessage("Fotoğraf en fazla 10 MB olabilir.");

        RuleFor(x => x.ContentType)
            .Must(type => FileLimits.AllowedPhotoContentTypes.Contains(type)).WithMessage("Fotoğraf JPG veya PNG olmalıdır.");
    }
}