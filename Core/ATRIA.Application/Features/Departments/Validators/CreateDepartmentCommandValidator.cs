using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Domain.Entities;
using FluentValidation;

namespace ATRIA.Application.Features.Departments.Validators;

// CreateDepartmentCommand'ın kuralları. ValidationBehavior bunu handler'dan ÖNCE çalıştırır;
// kurallardan biri tutmazsa handler hiç çalışmaz ve kullanıcıya 400 + hata listesi döner.
public class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator(IRepository<Department> repository)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Departman adı boş olamaz.")
            .MaximumLength(100).WithMessage("Departman adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Kapasite en az 1 kişi olmalı.")
            .LessThanOrEqualTo(500).WithMessage("Kapasite en fazla 500 kişi olabilir.");

        RuleFor(x => x.Floor)
            .GreaterThan(0).WithMessage("Kat numarası 1 veya daha büyük olmalı. Zemin kat lobiye ayrılmıştır.")
            // VERİTABANINA SORAN KURAL: Bu katta zaten bir departman var mı?
            // MustAsync: kural async çalışır (ValidationBehavior'da ValidateAsync kullanmamızın sebebi bu).
            // Şirket filtresi burada da otomatik: sadece giriş yapanın şirketinde aynı kat var mı diye bakar.
            .MustAsync(async (floor, cancellationToken) =>
            {
                bool floorTaken = await repository.AnyAsync(d => d.Floor == floor);
                return !floorTaken;   // true → kural geçer, false → hata
            })
            .WithMessage("Bu katta zaten bir departman var.");
    }
}