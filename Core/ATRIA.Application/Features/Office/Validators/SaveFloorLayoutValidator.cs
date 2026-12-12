using ATRIA.Application.Features.Office.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Office.Validators;

public class SaveFloorLayoutValidator : AbstractValidator<SaveFloorLayoutCommand>
{
    private const int MaxGroups = 20;
    private const int MinDesks = 2;
    private const int MaxDesks = 8;

    public SaveFloorLayoutValidator()
    {
        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Kat seçilmedi.");

        RuleFor(x => x.Groups)
            .NotNull().WithMessage("Düzen boş olamaz.")
            .Must(groups => groups.Count <= MaxGroups).WithMessage($"Bir katta en fazla {MaxGroups} masa grubu olabilir.")
            // Bir kişi düzende en fazla bir kez geçebilir (iki masada birden oturamaz)
            .Must(HaveNoDuplicatePeople).WithMessage("Bir kişi aynı anda iki masaya yerleştirilemez.");

        // RuleForEach: listedeki HER grup için aynı kurallar
        RuleForEach(x => x.Groups).ChildRules(group =>
        {
            group.RuleFor(g => g.Name)
                .NotEmpty().WithMessage("Grup adı boş olamaz.")
                .MaximumLength(50).WithMessage("Grup adı en fazla 50 karakter olabilir.");

            group.RuleFor(g => g.DeskCount)
                .InclusiveBetween(MinDesks, MaxDesks).WithMessage($"Bir grupta {MinDesks} ile {MaxDesks} arasında masa olabilir.");

            group.RuleFor(g => g.Desks)
                .Must((g, desks) => desks.Count == g.DeskCount).WithMessage("Masa listesi, masa sayısıyla aynı uzunlukta olmalıdır.");
        });
    }

    private static bool HaveNoDuplicatePeople(IReadOnlyList<DeskGroupInput> groups)
    {
        List<Guid> people = groups
            .SelectMany(g => g.Desks)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        return people.Count == people.Distinct().Count();
    }
}