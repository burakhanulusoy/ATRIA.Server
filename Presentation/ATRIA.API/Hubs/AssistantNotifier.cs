using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// IAssistantNotifier'ın SignalR ile uygulanışı: sadece sohbetin sahibine, bütün sekmelerine
public class AssistantNotifier(IHubContext<AppHub, IAppClient> hubContext) : IAssistantNotifier
{
    public async Task ChangedAsync(Guid userId, AssistantChangedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).AssistantChanged(message);
    }
}