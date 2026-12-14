using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Yönetici dışındaki herkesin mikrofonunu kapat. Cevap: kapatılan mikrofon sayısı.
public record MuteAllCommand(Guid MeetingId) : IRequest<BaseResult<int>>;