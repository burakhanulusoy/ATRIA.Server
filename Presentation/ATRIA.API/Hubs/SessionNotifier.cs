using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// ISessionNotifier'ın SignalR ile uygulanışı: kişinin bütün açık sekmelerine "oturumların değişti".
// Angular token'ını yeniler; eski oturumsa yenileme 401 alır ve giriş ekranına döner.
// Hesap güvenliğe alınınca (P8) İK'lara ve müdüre AccountSecured.
public class SessionNotifier(IHubContext<AppHub, IAppClient> hubContext) : ISessionNotifier
{
    public async Task SessionsChangedAsync(Guid userId)
    {
        await hubContext.Clients.User(userId.ToString()).SessionsChanged();
    }

    public async Task AccountSecuredAsync(IReadOnlyCollection<Guid> recipientIds, Guid securedUserId)
    {
        if (recipientIds.Count == 0)
        {
            return;
        }

        await hubContext.Clients.Users(recipientIds.Select(id => id.ToString()).ToList())
            .AccountSecured(new AccountSecuredMessage(securedUserId));
    }
}