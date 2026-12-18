using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// ISessionNotifier'ın SignalR ile uygulanışı: kişinin bütün açık sekmelerine "oturumların değişti".
// Angular token'ını yeniler; eski oturumsa yenileme 401 alır ve giriş ekranına döner.
public class SessionNotifier(IHubContext<AppHub, IAppClient> hubContext) : ISessionNotifier
{
    public async Task SessionsChangedAsync(Guid userId)
    {
        await hubContext.Clients.User(userId.ToString()).SessionsChanged();
    }
}