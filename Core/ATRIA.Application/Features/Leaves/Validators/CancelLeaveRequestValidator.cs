using ATRIA.Application.Features.Leaves.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Leaves.Validators;

// İK için gerekçe zorunluluğu handler'da (kimin iptal ettiğini validator bilemez)
public class CancelLeaveRequestValidator : AbstractValidator<CancelLeaveRequestCommand>
{
    public CancelLeaveRequestValidator()
    {
        RuleFor(x => x.LeaveRequestId)
            .NotEmpty().WithMessage("İzin talebi seçilmedi.");

        RuleFor(x => x.Reason)
            .MaximumLength(1000).WithMessage("Açıklama en fazla 1000 karakter olabilir.");
    }
}