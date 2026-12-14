using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Kişinin mikrofonunu, kamerasını ya da ekran paylaşımını kapat (sadece yönetici). Açmak kişinin kendisine kalır.
public record MuteParticipantCommand(Guid MeetingId, Guid UserId, MeetingTrackKind Kind) : IRequest<BaseResult<bool>>;