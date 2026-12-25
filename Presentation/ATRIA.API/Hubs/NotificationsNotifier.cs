using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// INotificationsNotifier'ın SignalR ile uygulanışı: sadece bildirimin sahibine, bütün sekmelerine.
// Uygulama sahibi OwnerHub'a, diğer herkes AppHub'a bağlıdır; kişi bağlı olmadığı hub'da hiçbir şey almaz.
public class NotificationsNotifier(
    IHubContext<AppHub, IAppClient> appHub,
    IHubContext<OwnerHub, IOwnerClient> ownerHub) : INotificationsNotifier
{
    public async Task ChangedAsync(Guid userId, NotificationsChangedMessage message)
    {
        await appHub.Clients.User(userId.ToString()).NotificationsChanged(message);
        await ownerHub.Clients.User(userId.ToString()).NotificationsChanged(message);
    }
}