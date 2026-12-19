using ATRIA.Application.Constants;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Domain.Enums;
using FluentValidation;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Validators;

// "Yeni şirket kur" formunun kuralları. Kararlar: proje notları, "Uygulama sahibi O1 kararları (19 Aralık 2026)".
public class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    private const int AllDaysMask = 127;       // Pzt..Paz bayraklarının toplamı (1+2+4+8+16+32+64)
    private const int MaxDepartments = 50;     // Kat 1-50: her katta bir departman
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public CreateCompanyCommandValidator()
    {
        // ---------- 1) ŞİRKET BİLGİLERİ ----------
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Şirket adı zorunludur.")
            .MaximumLength(200).WithMessage("Şirket adı en fazla 200 karakter olabilir.");

        RuleFor(x => x.Sector)
            .NotEmpty().WithMessage("Sektör zorunludur.")
            .MaximumLength(100).WithMessage("Sektör en fazla 100 karakter olabilir.");

        RuleFor(x => x.TaxOffice)
            .NotEmpty().WithMessage("Vergi dairesi zorunludur.")
            .MaximumLength(100).WithMessage("Vergi dairesi en fazla 100 karakter olabilir.");

        // Vergi no 10 hane; şahıs şirketinde T.C. kimlik no (11 hane)
        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage("Vergi no zorunludur.")
            .Matches(@"^\d{10,11}$").WithMessage("Vergi no 10 haneli (şahıs şirketinde T.C. kimlik no 11 haneli) olmalıdır.");

        // Şirket telefonu sabit hat da olabilir: +90 ve 10 hane
        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Telefon zorunludur.")
            .Matches(@"^\+90\d{10}$").WithMessage("Telefon 10 haneli olmalıdır.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Adres zorunludur.")
            .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");

        // ---------- 2) MESAİ SAATLERİ ----------
        RuleFor(x => x.WorkEndTime)
            .GreaterThan(x => x.WorkStartTime).WithMessage("Mesai bitişi, başlangıçtan sonra olmalıdır.");

        RuleFor(x => x.WorkDays)
            .Must(days => days != WorkDays.None && ((int)days & ~AllDaysMask) == 0)
            .WithMessage("En az bir çalışma günü seçin.");

        // ---------- 3) DEPARTMANLAR ----------
        RuleFor(x => x.Departments)
            .NotEmpty().WithMessage("En az bir departman ekleyin.");

        RuleFor(x => x.Departments)
            .Must(list => list.Count <= MaxDepartments).WithMessage($"En fazla {MaxDepartments} departman eklenebilir.")
            .Must(HaveDistinctFloors).WithMessage("Aynı katta iki departman olamaz.")
            .Must(HaveDistinctNames).WithMessage("Aynı adla iki departman olamaz.")
            .When(x => x.Departments is not null);

        RuleForEach(x => x.Departments).ChildRules(department =>
        {
            department.RuleFor(d => d.Floor)
                .InclusiveBetween(1, 50).WithMessage("Kat 1 ile 50 arasında olmalıdır.");

            department.RuleFor(d => d.Name)
                .NotEmpty().WithMessage("Departman adı zorunludur.")
                .MaximumLength(100).WithMessage("Departman adı en fazla 100 karakter olabilir.");

            department.RuleFor(d => d.Capacity)
                .InclusiveBetween(1, 500).WithMessage("Kapasite 1 ile 500 kişi arasında olmalıdır.");
        });

        // ---------- 4) MÜDÜR HESABI ----------
        RuleFor(x => x.ManagerFirstName)
            .NotEmpty().WithMessage("Müdürün adı zorunludur.")
            .MaximumLength(100).WithMessage("Ad en fazla 100 karakter olabilir.");

        RuleFor(x => x.ManagerLastName)
            .NotEmpty().WithMessage("Müdürün soyadı zorunludur.")
            .MaximumLength(100).WithMessage("Soyad en fazla 100 karakter olabilir.");

        RuleFor(x => x.ManagerEmail)
            .NotEmpty().WithMessage("Müdürün e-postası zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        // Doğrulama kodları bu numaraya gider: cep telefonu olmalı
        RuleFor(x => x.ManagerPhone)
            .NotEmpty().WithMessage("Müdürün cep telefonu zorunludur.")
            .Matches(@"^\+905\d{9}$").WithMessage("Cep telefonu 5 ile başlayan 10 haneli olmalıdır.");

        // ---------- 5) ABONELİK ----------
        RuleFor(x => x.Plan)
            .IsInEnum().WithMessage("Geçerli bir paket seçin.");

        RuleFor(x => x.UserLimit)
            .InclusiveBetween(1, 10_000).WithMessage("Kişi sınırı 1 ile 10.000 arasında olmalıdır.");

        // Deneme paketinde bitiş otomatik (bugün + 30 gün); diğerlerinde elle girilir ve bugünden sonra olmalı
        RuleFor(x => x.SubscriptionEndDate)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Bitiş tarihi zorunludur.")
            .Must(date => date > AppTimeZone.TodayInTurkey()).WithMessage("Bitiş tarihi bugünden sonra olmalıdır.")
            .When(x => x.Plan != SubscriptionPlan.Trial);
    }

    private static bool HaveDistinctFloors(IReadOnlyList<NewCompanyDepartment> departments)
    {
        return departments.Select(d => d.Floor).Distinct().Count() == departments.Count;
    }

    // "Muhasebe" ile " muhasebe " aynı sayılır
    private static bool HaveDistinctNames(IReadOnlyList<NewCompanyDepartment> departments)
    {
        List<string> names = departments
            .Where(d => !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => d.Name.Trim().ToLower(Turkish))
            .ToList();

        return names.Distinct().Count() == names.Count;
    }
}