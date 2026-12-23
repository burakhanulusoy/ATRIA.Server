using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// ISupportNotifier'ın SignalR ile uygulanışı: şirket tarafı AppHub'dan, uygulama sahibi OwnerHub'dan
public class SupportNotifier(
    IHubContext<AppHub, IAppClient> appHub,
    IHubContext<OwnerHub, IOwnerClient> ownerHub) : ISupportNotifier
{
    public async Task CompanyTicketChangedAsync(IReadOnlyCollection<Guid> userIds, Guid ticketId)
    {
        List<string> ids = userIds.Select(id => id.ToString()).ToList();
        await appHub.Clients.Users(ids).SupportTicketChanged(new SupportTicketChangedMessage(ticketId));
    }

    // All: OwnerHub'a sadece uygulama sahibi bağlanabilir
    public async Task OwnerTicketChangedAsync(Guid ticketId)
    {
        await ownerHub.Clients.All.SupportTicketChanged(new SupportTicketChangedMessage(ticketId));
    }
}