using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;

namespace ATRIA.IntegrationTests.Setup;

// LiveKit'in (görüntü ve ses sunucusu) yerine geçer: oda açılmış sayılır, ses ve görüntü yoktur.
// Kimin girebileceğine LiveKit değil Atria karar verir; testler o kararı dener.
public sealed class FakeLiveKit : ILiveKitService
{
    // Bilet kişiye özeldir: testte kimin için kesildiği görülsün diye içinde kişinin Id'si var
    public LiveKitJoinInfo CreateJoinInfo(string roomName, Guid userId, string displayName)
    {
        return new LiveKitJoinInfo("wss://livekit.test", $"ticket:{roomName}:{userId}");
    }

    // 10 dakikada bir çalışan temizlik işi "odası yok" deyip test toplantısını kapatmasın: LiveKit'e ulaşılamıyor sayılır
    public Task<IReadOnlyDictionary<string, IReadOnlySet<Guid>>> GetActiveRoomsAsync(CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("Testte LiveKit yok.");
    }

    public Task PingAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task EnsureRoomAsync(string roomName, int maxParticipants, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task DeleteRoomAsync(string roomName, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task RemoveParticipantAsync(string roomName, Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task SetHandRaisedAsync(string roomName, Guid userId, bool raised, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<bool> MuteTrackAsync(string roomName, Guid userId, MeetingTrackKind kind, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public Task<int> MuteAllMicrophonesAsync(string roomName, Guid exceptUserId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(0);
    }

    public Task<bool> IsInRoomAsync(string roomName, Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public LiveKitWebhookEvent? ParseWebhook(byte[] body, string? authorizationHeader)
    {
        return null;
    }
}