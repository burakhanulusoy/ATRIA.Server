using ATRIA.Application.Features.People.Queries;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

// Liste filtresiyle aynı kurallar (sayfa kuralları hariç)
public class ExportPeopleValidator : AbstractValidator<ExportPeopleQuery>
{
    private static readonly string[] FilterableRoles =
        [RoleNames.Manager, RoleNames.HumanResources, RoleNames.DepartmentManager, RoleNames.Employee];

    public ExportPeopleValidator()
    {
        RuleFor(x => x.Role)
            .Must(role => FilterableRoles.Contains(role)).WithMessage("Rol geçerli değil.")
            .When(x => !string.IsNullOrEmpty(x.Role));

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("Arama en fazla 100 karakter olabilir.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Hesap durumu geçerli değil.")
            .When(x => x.Status.HasValue);
    }
}