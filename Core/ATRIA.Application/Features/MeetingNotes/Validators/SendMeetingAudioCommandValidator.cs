using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.MeetingNotes.Commands;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Domain.Constants;
using FluentValidation;

namespace ATRIA.Application.Features.MeetingNotes.Validators;

public class SendMeetingAudioCommandValidator : AbstractValidator<SendMeetingAudioCommand>
{
    // Sesin yolda geçirdiği süre için pay
    private static readonly TimeSpan TravelTime = TimeSpan.FromMinutes(1);

    public SendMeetingAudioCommandValidator()
    {
        RuleFor(x => x.PartId).NotEmpty().WithMessage("Parçanın numarası belirtilmeli.");

        RuleFor(x => x.StartedAgoMs)
            .InclusiveBetween(0, (int)(MeetingNotesLimits.MaxWaitInBrowser + TravelTime).TotalMilliseconds)
            .WithMessage("Bu konuşma çok eski.");

        RuleFor(x => x.Wav).Must(HasExpectedLength).WithMessage(MeetingNotesTexts.UnreadableAudio);
    }

    private static bool HasExpectedLength(byte[] wav)
    {
        decimal? seconds = WavAudio.ReadSeconds(wav);
        return seconds >= MeetingNotesLimits.MinPartSeconds && seconds <= MeetingNotesLimits.MaxPartSeconds;
    }
}