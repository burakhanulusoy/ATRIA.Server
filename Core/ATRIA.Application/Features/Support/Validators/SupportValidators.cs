using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Support.Validators;

public class CreateSupportTicketValidator : AbstractValidator<CreateSupportTicketCommand>
{
    public CreateSupportTicketValidator()
    {
        RuleFor(x => x.Topic).IsInEnum().WithMessage("Konu seçin.");
        RuleFor(x => x.Priority).IsInEnum().When(x => x.Priority.HasValue).WithMessage("Öncelik geçersiz.");

        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Başlık yazın.")
            .MaximumLength(SupportRules.TitleMaxLength).WithMessage($"Başlık en fazla {SupportRules.TitleMaxLength} karakter olabilir.");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Açıklama yazın.")
            .Must(text => text.Trim().Length >= SupportRules.DescriptionMinLength)
            .WithMessage($"Biraz daha ayrıntı yazın, en az {SupportRules.DescriptionMinLength} karakter olmalı.")
            .MaximumLength(SupportRules.ContentMaxLength).WithMessage($"Açıklama en fazla {SupportRules.ContentMaxLength} karakter olabilir.");

        this.AddFileRules();
    }
}

// Müşterinin ve Atria'nın cevabı: metin ya da en az bir dosya
public abstract class SupportReplyValidator<T> : AbstractValidator<T> where T : ISupportReply
{
    protected SupportReplyValidator()
    {
        RuleFor(x => x.Content)
            .Must((reply, text) => !string.IsNullOrWhiteSpace(text) || reply.Attachments is { Count: > 0 })
            .WithMessage("Cevap yazın ya da dosya ekleyin.");

        RuleFor(x => x.Content)
            .MaximumLength(SupportRules.ContentMaxLength).WithMessage($"Cevap en fazla {SupportRules.ContentMaxLength} karakter olabilir.");

        this.AddFileRules();
    }
}

public class ReplySupportTicketValidator : SupportReplyValidator<ReplySupportTicketCommand>
{
}

public class ReplyAsAtriaValidator : SupportReplyValidator<ReplyAsAtriaCommand>
{
}

public class AddSupportNoteValidator : AbstractValidator<AddSupportNoteCommand>
{
    public AddSupportNoteValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Not yazın.")
            .MaximumLength(SupportRules.ContentMaxLength).WithMessage($"Not en fazla {SupportRules.ContentMaxLength} karakter olabilir.");
    }
}

public class UpdateSupportTicketValidator : AbstractValidator<UpdateSupportTicketCommand>
{
    public UpdateSupportTicketValidator()
    {
        RuleFor(x => x.Topic).IsInEnum().WithMessage("Konu geçersiz.");
        RuleFor(x => x.Priority).IsInEnum().WithMessage("Öncelik geçersiz.");
    }
}

// Beyan edilen boyut ve tür. Gerçekleri, mesaj gönderilirken S3'ten okunup yeniden kontrol edilir (SupportAttachmentService).
public class CreateSupportUploadUrlValidator : AbstractValidator<CreateSupportUploadUrlCommand>
{
    public CreateSupportUploadUrlValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().WithMessage("Dosya adı boş.").MaximumLength(255).WithMessage("Dosya adı çok uzun.");
        RuleFor(x => x.ContentType).Must(SupportRules.IsAllowedFile).WithMessage("Bu dosya eklenemez. Görüntü (PNG, JPG, WEBP) ya da PDF seçin.");
        RuleFor(x => x.SizeInBytes)
            .GreaterThan(0).WithMessage("Dosya boş.")
            .LessThanOrEqualTo(SupportRules.MaxFileSizeBytes).WithMessage("Dosya en fazla 10 MB olabilir.");
    }
}

public class GetSupportTicketsValidator : AbstractValidator<GetSupportTicketsQuery>
{
    public GetSupportTicketsValidator()
    {
        RuleFor(x => x.Search).MaximumLength(100).WithMessage("Arama en fazla 100 karakter olabilir.");
    }
}

public class GetSupportAdminTicketsValidator : AbstractValidator<GetSupportAdminTicketsQuery>
{
    public GetSupportAdminTicketsValidator()
    {
        RuleFor(x => x.Search).MaximumLength(100).WithMessage("Arama en fazla 100 karakter olabilir.");
    }
}

// Yeni talep ve cevapların ortak dosya kuralları
public static class SupportFileRules
{
    public static void AddFileRules<T>(this AbstractValidator<T> validator) where T : ISupportFiles
    {
        validator.RuleFor(x => x.Attachments)
            .Must(files => files!.Count <= SupportRules.MaxFilesPerMessage)
            .WithMessage($"En fazla {SupportRules.MaxFilesPerMessage} dosya eklenebilir.")
            .When(x => x.Attachments is not null);

        validator.RuleForEach(x => x.Attachments).ChildRules(file =>
        {
            file.RuleFor(f => f.UploadId).NotEmpty().WithMessage("Dosya bulunamadı.");
            file.RuleFor(f => f.FileName).NotEmpty().WithMessage("Dosya adı boş.").MaximumLength(255).WithMessage("Dosya adı çok uzun.");
            file.RuleFor(f => f.ContentType).Must(SupportRules.IsAllowedFile).WithMessage("Bu dosya eklenemez. Görüntü (PNG, JPG, WEBP) ya da PDF seçin.");
        });
    }
}