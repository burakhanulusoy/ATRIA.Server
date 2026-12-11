using ATRIA.Application.Features.People.Queries;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

public class GetPeopleValidator : AbstractValidator<GetPeopleQuery>
{
    private static readonly string[] FilterableRoles =
        [RoleNames.Manager, RoleNames.HumanResources, RoleNames.DepartmentManager, RoleNames.Employee];

    public GetPeopleValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Sayfa numarası 1'den küçük olamaz.")
            .When(x => x.Page.HasValue);

        // Üst sınır: biri pageSize=1000000 yazıp bütün şirketi tek seferde çekmesin
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50).WithMessage("Sayfa boyutu 1 ile 50 arasında olmalıdır.")
            .When(x => x.PageSize.HasValue);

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