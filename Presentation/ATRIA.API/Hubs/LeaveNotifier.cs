using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// ILeaveNotifier'ın SignalR ile uygulanışı.
// Clients.Users(...): sadece bu kişilere, açık olan BÜTÜN sekmeleriyle gönderir (kullanıcı Id'si token'dan gelir).
// Şirket grubuna değil kişilere gidiyor: başkasının izin talebi tüm şirkete duyurulmaz.
public class LeaveNotifier(IHubContext<AppHub, IAppClient> hubContext) : ILeaveNotifier
{
    public async Task LeaveRequestChangedAsync(IReadOnlyCollection<Guid> userIds, LeaveRequestChangedMessage message)
    {
        List<string> ids = userIds.Select(id => id.ToString()).ToList();
        await hubContext.Clients.Users(ids).LeaveRequestChanged(message);
    }
}