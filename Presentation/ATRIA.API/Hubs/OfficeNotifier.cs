using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// IOfficeNotifier'ın SignalR ile uygulanışı.
// IHubContext: hub'ın DIŞINDAN (handler, servis) bağlı istemcilere mesaj göndermenin yolu.
public class OfficeNotifier(IHubContext<OfficeHub, IOfficeClient> hubContext) : IOfficeNotifier
{
    public async Task LayoutChangedAsync(Guid companyId, Guid departmentId)
    {
        // Sadece o şirketin grubuna
        await hubContext.Clients.Group(OfficeHub.CompanyGroup(companyId)).LayoutChanged(new LayoutChangedMessage(departmentId));
    }
    public async Task PresenceChangedAsync(Guid companyId, Guid userId, PresenceStatus status)
    {
        await hubContext.Clients.Group(OfficeHub.CompanyGroup(companyId)).PresenceChanged(new PresenceChangedMessage(userId, status));
    }
}