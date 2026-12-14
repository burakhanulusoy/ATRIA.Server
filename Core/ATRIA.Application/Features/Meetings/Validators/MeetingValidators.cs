using ATRIA.Application.Constants;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.WorkTasks.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using FluentValidation;

namespace ATRIA.Application.Features.Meetings.Validators;

public class StartMeetingValidator : AbstractValidator<StartMeetingCommand>
{
    private const int MaxInvitees = MeetingLimits.MaxCapacity - 1;   // Açan + 49 kişi

    public StartMeetingValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(120).WithMessage("Toplantı başlığı en fazla 120 karakter olabilir.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Toplantı türü geçersiz.");

        RuleFor(x => x.InviteeIds)
            .Must(ids => ids is null || ids.Count <= MaxInvitees).WithMessage($"En fazla {MaxInvitees} kişi davet edilebilir.");

        // Gizli toplantıya kimse istek gönderemez: davetsiz gizli toplantı anlamsız olur
        RuleFor(x => x.InviteeIds)
            .Must(ids => ids is not null && ids.Count > 0)
            .When(x => x.Type == MeetingType.Secret)
            .WithMessage("Gizli toplantı için en az bir kişi davet edin.");
    }
}

public class InviteToMeetingValidator : AbstractValidator<InviteToMeetingCommand>
{
    public InviteToMeetingValidator()
    {
        RuleFor(x => x.UserIds)
            .NotEmpty().WithMessage("Davet edilecek kişiyi seçin.")
                       .Must(ids => ids.Count < MeetingLimits.MaxCapacity).WithMessage($"En fazla {MeetingLimits.MaxCapacity - 1} kişi davet edilebilir.");
    }
}



public class MuteParticipantValidator : AbstractValidator<MuteParticipantCommand>
{
    public MuteParticipantValidator()
    {
        RuleFor(x => x.Kind)
            .IsInEnum().WithMessage("Kapatılacak yayın türü geçersiz.");
    }
}

public class ChangeMeetingCapacityValidator : AbstractValidator<ChangeMeetingCapacityCommand>
{
    public ChangeMeetingCapacityValidator()
    {
        RuleFor(x => x.Capacity)
            .InclusiveBetween(MeetingLimits.MinCapacity, MeetingLimits.MaxCapacity)
            .WithMessage($"Kapasite {MeetingLimits.MinCapacity} ile {MeetingLimits.MaxCapacity} kişi arasında olmalıdır.");
    }
}

public class SendMeetingMessageValidator : AbstractValidator<SendMeetingMessageCommand>
{
    public SendMeetingMessageValidator()
    {
        RuleFor(x => x.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("Mesaj boş olamaz.")
            .MaximumLength(2000).WithMessage("Mesaj en fazla 2000 karakter olabilir.");
    }
}


// ---------- TOPLANTI GÖREVLERİ ----------
// Toplantıda verilen görev bugün ya da sonrası için (toplantı bugün; geçmiş tarihli görev anlamsız).

public class AssignMeetingTaskValidator : AbstractValidator<AssignMeetingTaskCommand>
{
    public AssignMeetingTaskValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Görevin başlığını yazın.")
            .MaximumLength(WorkTaskRules.TitleMaxLength).WithMessage($"Başlık en fazla {WorkTaskRules.TitleMaxLength} karakter olabilir.");

        RuleFor(x => x.Note)
            .MaximumLength(WorkTaskRules.NoteMaxLength).WithMessage($"Not en fazla {WorkTaskRules.NoteMaxLength} karakter olabilir.");

        RuleFor(x => x.DueDate)
            .Must(date => date is null || (date >= AppTimeZone.TodayInTurkey() && date.Value.Year <= 2100))
            .WithMessage("Bitiş tarihi bugün ya da sonrası olmalı.");
    }
}

public class UpdateMeetingTaskValidator : AbstractValidator<UpdateMeetingTaskCommand>
{
    public UpdateMeetingTaskValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Görevin başlığını yazın.")
            .MaximumLength(WorkTaskRules.TitleMaxLength).WithMessage($"Başlık en fazla {WorkTaskRules.TitleMaxLength} karakter olabilir.");

        RuleFor(x => x.Note)
            .MaximumLength(WorkTaskRules.NoteMaxLength).WithMessage($"Not en fazla {WorkTaskRules.NoteMaxLength} karakter olabilir.");

        RuleFor(x => x.DueDate)
            .Must(date => date >= AppTimeZone.TodayInTurkey() && date.Year <= 2100)
            .WithMessage("Bitiş tarihi bugün ya da sonrası olmalı.");
    }
}

public class RespondToMeetingTaskValidator : AbstractValidator<RespondToMeetingTaskCommand>
{
    public RespondToMeetingTaskValidator()
    {
        // Reddederken gerekçe zorunlu (proje kuralı)
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Reddetme gerekçesini yazın.")
            .When(x => !x.Accept);

        RuleFor(x => x.Reason)
            .MaximumLength(MeetingTaskRules.ReasonMaxLength).WithMessage($"Gerekçe en fazla {MeetingTaskRules.ReasonMaxLength} karakter olabilir.");
    }
}

public class RequestMeetingTaskCancelValidator : AbstractValidator<RequestMeetingTaskCancelCommand>
{
    public RequestMeetingTaskCancelValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("İptal isteğinin gerekçesini yazın.")
            .MaximumLength(MeetingTaskRules.ReasonMaxLength).WithMessage($"Gerekçe en fazla {MeetingTaskRules.ReasonMaxLength} karakter olabilir.");
    }
}