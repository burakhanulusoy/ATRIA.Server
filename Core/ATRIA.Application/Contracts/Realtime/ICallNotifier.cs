namespace ATRIA.Application.Contracts.Realtime;

// Birebir aramanın canlı yayın yolu (uygulaması API'de: CallNotifier, IHubContext ile).
// Kime gideceğine CallNotificationService karar verir; burası sadece gönderir. Her mesaj kişinin BÜTÜN sekmelerine gider.
public interface ICallNotifier
{
    Task IncomingAsync(Guid calleeId, CallIncomingMessage message);
    Task AcceptedAsync(IReadOnlyCollection<Guid> userIds, CallAcceptedMessage message);
    Task EndedAsync(IReadOnlyCollection<Guid> userIds, CallEndedMessage message);
}