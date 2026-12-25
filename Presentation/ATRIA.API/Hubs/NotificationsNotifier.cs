using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// INotificationsNotifier'ın SignalR ile uygulanışı: sadece bildirimin sahibine, bütün sekmelerine
public class NotificationsNotifier(IHubContext<AppHub, IAppClient> hubContext) : INotificationsNotifier
{
    public async Task ChangedAsync(Guid userId, NotificationsChangedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).NotificationsChanged(message);
    }
}