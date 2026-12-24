using ATRIA.Application.Base;
using ATRIA.Application.Features.MeetingNotes.Results;
using MediatR;

namespace ATRIA.Application.Features.MeetingNotes.Commands;

// StartedAgoMs: konuşma kaç milisaniye önce başladı. Saat değil süre gelir, çünkü bilgisayarların saatleri farklı olabilir.
public record SendMeetingAudioCommand(Guid MeetingId, Guid PartId, int StartedAgoMs, bool HasLostSpeech, byte[] Wav)
    : IRequest<BaseResult<MeetingAudioResult>>;