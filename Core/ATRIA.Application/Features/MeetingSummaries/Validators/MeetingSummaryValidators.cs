using ATRIA.Application.Features.MeetingSummaries.Commands;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.MeetingSummaries.Validators;

public class EditMeetingSummaryCommandValidator : AbstractValidator<EditMeetingSummaryCommand>
{
    public EditMeetingSummaryCommandValidator()
    {
        RuleFor(x => x.Overview)
            .NotEmpty().WithMessage("Kısa özet boş bırakılamaz.")
            .MaximumLength(MeetingSummaryRules.MaxOverviewLength).WithMessage($"Kısa özet en fazla {MeetingSummaryRules.MaxOverviewLength} karakter olabilir.");

        RuleFor(x => x.Decisions).Must(HasAllowedSize).WithMessage(SizeMessage("Alınan kararlar"));
        RuleFor(x => x.Topics).Must(HasAllowedSize).WithMessage(SizeMessage("Konuşulan konular"));
        RuleFor(x => x.OpenIssues).Must(HasAllowedSize).WithMessage(SizeMessage("Açık kalan konular"));
    }

    private static bool HasAllowedSize(IReadOnlyList<string>? items)
    {
        return items is null
            || (items.Count <= MeetingSummaryRules.MaxItems && items.All(i => i is null || i.Length <= MeetingSummaryRules.MaxItemLength));
    }

    private static string SizeMessage(string section)
    {
        return $"{section} en fazla {MeetingSummaryRules.MaxItems} satır, her satır en fazla {MeetingSummaryRules.MaxItemLength} karakter olabilir.";
    }
}

public class ShareMeetingSummaryCommandValidator : AbstractValidator<ShareMeetingSummaryCommand>
{
    public ShareMeetingSummaryCommandValidator()
    {
        RuleFor(x => x.UserIds).NotEmpty().WithMessage("En az bir kişi seçilmeli.");
    }
}