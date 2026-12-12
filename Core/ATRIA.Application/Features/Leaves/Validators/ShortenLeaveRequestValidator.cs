using ATRIA.Application.Features.Leaves.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

public class ShortenLeaveRequestValidator : AbstractValidator<ShortenLeaveRequestCommand>
{
    public ShortenLeaveRequestValidator()
    {
        RuleFor(x => x.LeaveRequestId)
            .NotEmpty().WithMessage("İzin talebi seçilmedi.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Kısaltma gerekçesi zorunludur.");

        // 900: handler gerekçenin önüne eski ve yeni tarihi ekliyor; geçmişteki Note sütunu 1000 karakter
        RuleFor(x => x.Reason)
            .MaximumLength(900).WithMessage("Gerekçe en fazla 900 karakter olabilir.");
    }
}