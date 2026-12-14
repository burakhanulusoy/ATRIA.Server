using ATRIA.Application.Constants;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Helpers;
using FluentValidation;

namespace ATRIA.Application.Features.WorkTasks.Validators;

public class CreatePersonalTaskValidator : AbstractValidator<CreatePersonalTaskCommand>
{
    public CreatePersonalTaskValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Görevin başlığını yazın.")
            .MaximumLength(WorkTaskRules.TitleMaxLength).WithMessage($"Başlık en fazla {WorkTaskRules.TitleMaxLength} karakter olabilir.");

        RuleFor(x => x.Note)
            .MaximumLength(WorkTaskRules.NoteMaxLength).WithMessage($"Not en fazla {WorkTaskRules.NoteMaxLength} karakter olabilir.");

        // Yeni görev bugün ya da sonrası için. Must: "bugün" her istekte yeniden hesaplanır.
        RuleFor(x => x.DueDate)
            .Must(date => date >= AppTimeZone.TodayInTurkey()).WithMessage("Bitiş tarihi bugün ya da sonrası olmalı.")
            .Must(date => date.Year <= 2100).WithMessage("Geçerli bir tarih seçin.");
    }
}

// Düzenlemede "bugün ya da sonrası" kuralı handler'da: tarih DEĞİŞMİYORSA eski (geçmiş) tarih kalabilir.
// Bunu bilmek için görevin kayıtlı tarihine bakmak gerekir; validator veritabanına bakmaz.
public class UpdatePersonalTaskValidator : AbstractValidator<UpdatePersonalTaskCommand>
{
    public UpdatePersonalTaskValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Görevin başlığını yazın.")
            .MaximumLength(WorkTaskRules.TitleMaxLength).WithMessage($"Başlık en fazla {WorkTaskRules.TitleMaxLength} karakter olabilir.");

        RuleFor(x => x.Note)
            .MaximumLength(WorkTaskRules.NoteMaxLength).WithMessage($"Not en fazla {WorkTaskRules.NoteMaxLength} karakter olabilir.");

        RuleFor(x => x.DueDate.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Geçerli bir tarih seçin.");
    }
}


// İade notu zorunlu (proje kuralı): kişi neyi düzelteceğini bilsin
public class ReturnTaskValidator : AbstractValidator<ReturnTaskCommand>
{
    public const int NoteMaxLength = 500;

    public ReturnTaskValidator()
    {
        RuleFor(x => x.Note)
            .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage("Onaylamama sebebini yazın.")
            .MaximumLength(NoteMaxLength).WithMessage($"Not en fazla {NoteMaxLength} karakter olabilir.");
    }
}


