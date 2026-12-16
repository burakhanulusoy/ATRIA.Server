using ATRIA.Application.Constants;
using ATRIA.Application.Features.Reports.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Reports.Validators;

// Dönem kuralları (15 Aralık 2026): en fazla 12 ay, bitiş başlangıçtan önce olamaz, gelecekte başlayamaz.
// Bitiş bugünden sonraysa hata değil: bugüne kırpılır (PersonalReportBuilder).
public class GetMyReportValidator : AbstractValidator<GetMyReportQuery>
{
    public GetMyReportValidator()
    {
        RuleFor(x => x.From)
            .Must(from => from is null || from <= AppTimeZone.TodayInTurkey())
            .WithMessage("Rapor dönemi gelecekte başlayamaz.");

        RuleFor(x => x.To)
            .Must((query, to) => to >= query.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("Dönemin bitişi başlangıcından önce olamaz.");

        RuleFor(x => x.To)
            .Must((query, to) => to < query.From!.Value.AddMonths(12))
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("Rapor dönemi en fazla 12 ay olabilir.");
    }
}