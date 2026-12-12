using ATRIA.Application.Features.Leaves.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

// Sadece isteğin kendi içindeki kurallar. Yetki ve talebin adımı handler'da (veritabanı gerekiyor).
public class DecideLeaveRequestValidator : AbstractValidator<DecideLeaveRequestCommand>
{
    public DecideLeaveRequestValidator()
    {
        RuleFor(x => x.LeaveRequestId)
            .NotEmpty().WithMessage("İzin talebi seçilmedi.");

        // NotEmpty metinde null, boş ve SADECE BOŞLUKTAN oluşan değeri reddeder ("   " gerekçe sayılmaz)
        RuleFor(x => x.Note)
            .NotEmpty().When(x => !x.Approve)
            .WithMessage("Ret gerekçesi zorunludur.");

        // Geçmiş tablosundaki Note sütunu 1000 karakter
        RuleFor(x => x.Note)
            .MaximumLength(1000).WithMessage("Not en fazla 1000 karakter olabilir.");
    }
}