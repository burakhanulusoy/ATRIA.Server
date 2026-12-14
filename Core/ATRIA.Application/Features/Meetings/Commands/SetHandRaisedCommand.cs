using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// El kaldır / indir (içerideki herkes, sadece kendi eli)
public record SetHandRaisedCommand(Guid MeetingId, bool Raised) : IRequest<BaseResult<bool>>;