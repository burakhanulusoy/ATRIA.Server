using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;
using System.Text;

namespace ATRIA.Application.Features.Messaging.Validators;

public class ToggleReactionValidator : AbstractValidator<ToggleReactionCommand>
{
    public ToggleReactionValidator()
    {
        RuleFor(x => x.Emoji)
            .NotEmpty().WithMessage("Emoji seçilmedi.")
            .MaximumLength(16).WithMessage("Geçersiz emoji.")
            .Must(BeEmoji).WithMessage("Tepki olarak sadece emoji kullanılabilir.");
    }

    // Emoji: harf, rakam ya da boşluk içermemeli. Böylece "merhaba" gibi metinler tepki olarak gönderilemez.
    // Rune: tek bir Unicode karakteri. C#'ta char 16 bittir; emojiler çoğu zaman 2 char'lık tek bir "Rune"dur.
    private static bool BeEmoji(string emoji)
    {
        foreach (Rune rune in emoji.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(rune) || Rune.IsWhiteSpace(rune))
            {
                return false;
            }
        }

        return true;
    }
}