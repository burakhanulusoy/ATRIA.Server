using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// ICallNotifier'ın SignalR ile uygulanışı. Clients.User(s): kişinin bütün açık sekmeleri.
public class CallNotifier(IHubContext<AppHub, IAppClient> hubContext) : ICallNotifier
{
    public async Task IncomingAsync(Guid calleeId, CallIncomingMessage message)
    {
        await hubContext.Clients.User(calleeId.ToString()).CallIncoming(message);
    }

    public async Task AcceptedAsync(IReadOnlyCollection<Guid> userIds, CallAcceptedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).CallAccepted(message);
    }

    public async Task EndedAsync(IReadOnlyCollection<Guid> userIds, CallEndedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).CallEnded(message);
    }

    private static List<string> ToIds(IReadOnlyCollection<Guid> userIds)
    {
        return userIds.Select(id => id.ToString()).ToList();
    }
}