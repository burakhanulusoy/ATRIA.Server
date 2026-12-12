using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Office.Commands;

// Kişinin KENDİ durumunu seçmesi. Dönüş: ekranda görünen durum.
public record SetMyStatusCommand(PresenceStatus Status) : IRequest<BaseResult<PresenceStatus>>;