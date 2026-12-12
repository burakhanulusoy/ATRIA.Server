using ATRIA.Application.Constants;
using ATRIA.Application.Features.Messaging.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Messaging.Validators;

public class SendMessageValidator : AbstractValidator<SendMessageCommand>
{
    public const int MaxLength = 4000;   // Düz metin üzerinden

    public SendMessageValidator()
    {
        RuleFor(x => x.ConversationId)
            .NotEmpty().WithMessage("Sohbet seçilmedi.");

        // Metin ya da en az bir dosya olmalı
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Content) || (x.Attachments is not null && x.Attachments.Count > 0))
            .WithMessage("Mesaj boş olamaz.");

        RuleFor(x => x.Content)
            .MaximumLength(MaxLength).WithMessage($"Mesaj en fazla {MaxLength} karakter olabilir.");

        RuleFor(x => x.Attachments)
            .Must(list => list!.Count <= FileLimits.MaxAttachmentsPerMessage)
            .WithMessage($"Bir mesajda en fazla {FileLimits.MaxAttachmentsPerMessage} dosya gönderilebilir.")
            .When(x => x.Attachments is not null);

        RuleForEach(x => x.Attachments).ChildRules(file =>
        {
            file.RuleFor(f => f.UploadId).NotEmpty().WithMessage("Dosya bulunamadı.");
            file.RuleFor(f => f.FileName).NotEmpty().MaximumLength(255).WithMessage("Dosya adı geçersiz.");
            file.RuleFor(f => f.ContentType).Must(ChatFileTypes.IsAllowed).WithMessage("Bu dosya türü gönderilemez.");
        });
    }
}