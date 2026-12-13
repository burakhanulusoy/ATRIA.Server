using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Commands;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Handlers;

// LiveKit olaylarının işlendiği TEK yer.
// Şimdilik sadece kayda yazar (altyapının çalıştığını görmek için). Sonraki adımlarda:
//   participant_joined -> katılımcı bağlandı (IsConnected, giriş saati); yönetici döndüyse 60 saniye işi iptal
//   participant_left   -> katılımcı ayrıldı (bağlı kaldığı süre eklenir); yöneticiyse 60 saniye işi başlar
//   room_finished      -> oda 5 dakika boş kaldı: toplantı otomatik kapanır, görevler dağıtılır
public class ProcessLiveKitWebhookHandler(
    ILogger<ProcessLiveKitWebhookHandler> logger) : IRequestHandler<ProcessLiveKitWebhookCommand, BaseResult<bool>>
{
    public Task<BaseResult<bool>> Handle(ProcessLiveKitWebhookCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("LiveKit olayı: {EventType}, oda: {RoomName}, kişi: {UserId}, zaman: {OccurredAt}",
            request.Event.EventType, request.Event.RoomName, request.Event.UserId, request.Event.OccurredAt);

        return Task.FromResult(BaseResult<bool>.Success(true));
    }
}