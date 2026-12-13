using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// LiveKit'ten gelen, imzası doğrulanmış olay (biri bağlandı, ayrıldı, oda kapandı).
// Toplantının canlı durumu bu olaylarla veritabanına işlenir.
public record ProcessLiveKitWebhookCommand(LiveKitWebhookEvent Event) : IRequest<BaseResult<bool>>;