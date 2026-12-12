using ATRIA.Application.Features.Leaves.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class GetMyLeavesValidator : AbstractValidator<GetMyLeavesQuery>
{
    public GetMyLeavesValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).When(x => x.Page.HasValue).WithMessage("Sayfa numarası 1 ya da daha büyük olmalı.");

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).When(x => x.Year.HasValue).WithMessage("Yıl geçersiz.");

        RuleFor(x => x.Type)
            .IsInEnum().When(x => x.Type.HasValue).WithMessage("İzin türü geçersiz.");

        RuleFor(x => x.Status)
            .IsInEnum().When(x => x.Status.HasValue).WithMessage("Durum geçersiz.");
    }
}