using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.People.Validators;

public class UpdateWorkInfoValidator : AbstractValidator<UpdateWorkInfoCommand>
{
    // Bu sayfadan verilebilecek roller. Müdür yok: şirketin tek müdürü şirket kurulurken açılır.
    private static readonly string[] AssignableRoles = [RoleNames.Employee, RoleNames.DepartmentManager, RoleNames.HumanResources];

    // 4857 sayılı İş Kanunu'ndaki en düşük yıllık izin 14 iş günü. Üst sınır yanlış yazımları yakalamak için.
    private const int MinAnnualLeaveDays = 14;
    private const int MaxAnnualLeaveDays = 60;

    public UpdateWorkInfoValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Kişi seçilmedi.");

        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Departman seçin.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Ünvan zorunludur.")
            .MaximumLength(100).WithMessage("Ünvan en fazla 100 karakter olabilir.");

        RuleFor(x => x.Role)
            .Must(role => AssignableRoles.Contains(role)).WithMessage("Geçerli bir rol seçin.");

        // İşe başlama en fazla 1 yıl sonrası olabilir (yanlış yıl yazımını yakalar)
        RuleFor(x => x.StartDate)
            .Must(BeWithinOneYear).WithMessage("İşe başlama tarihi en fazla 1 yıl sonrası olabilir.")
            .When(x => x.StartDate.HasValue);

        RuleFor(x => x.WorkType)
            .IsInEnum().WithMessage("Çalışma şekli geçerli değil.")
            .When(x => x.WorkType.HasValue);

        RuleFor(x => x.ContractType)
            .IsInEnum().WithMessage("Sözleşme türü geçerli değil.")
            .When(x => x.ContractType.HasValue);

        // Belirsiz süreli sözleşmenin bitişi olmaz
        RuleFor(x => x.ContractEndDate)
            .Null().WithMessage("Belirsiz süreli sözleşmede bitiş tarihi olmaz.")
            .When(x => x.ContractType == ContractType.Indefinite);

        // Belirli süreli: bitiş, işe başlamadan sonra olmalı (ikisi de girildiyse)
        RuleFor(x => x.ContractEndDate)
            .GreaterThan(x => x.StartDate).WithMessage("Sözleşme bitişi, işe başlama tarihinden sonra olmalıdır.")
            .When(x => x.ContractType == ContractType.FixedTerm && x.ContractEndDate.HasValue && x.StartDate.HasValue);

        RuleFor(x => x.AnnualLeaveDays)
            .InclusiveBetween(MinAnnualLeaveDays, MaxAnnualLeaveDays)
            .WithMessage($"Yıllık izin {MinAnnualLeaveDays} ile {MaxAnnualLeaveDays} iş günü arasında olmalıdır.");


        // (YENİ) Hak değişikliğinin gerekçesi (zorunluluğu handler'da: sadece hesabı açık kişide ve hak değişince)
        RuleFor(x => x.AnnualLeaveChangeReason)
            .MaximumLength(500).WithMessage("Gerekçe en fazla 500 karakter olabilir.");

        // (YENİ) Yeni hak bu yıldan ya da gelecek yıldan itibaren geçerli olabilir (geçmiş yıllar değişmez)
        RuleFor(x => x.AnnualLeaveEffectiveYear)
            .Must(year => year == LeaveRules.TodayInTurkey().Year || year == LeaveRules.TodayInTurkey().Year + 1)
            .When(x => x.AnnualLeaveEffectiveYear.HasValue)
            .WithMessage("Yeni yıllık hak bu yıldan ya da gelecek yıldan itibaren geçerli olabilir.");
    }

    private static bool BeWithinOneYear(DateOnly? startDate)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        return startDate <= today.AddYears(1);
    }
}