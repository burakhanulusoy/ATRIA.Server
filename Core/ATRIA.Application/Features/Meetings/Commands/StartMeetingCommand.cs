using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantı başlat. Açan kişi yönetici olur ve hemen odaya girer (cevapta bileti var).
// Title boşsa "Zeynep Arslan'ın toplantısı". InviteeIds: açarken davet edilenler (gizli toplantıda en az biri zorunlu).
public record StartMeetingCommand(string? Title, MeetingType Type, List<Guid>? InviteeIds) : IRequest<BaseResult<MeetingJoinResult>>;