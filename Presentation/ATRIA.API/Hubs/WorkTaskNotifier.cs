using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// IWorkTaskNotifier'ın SignalR ile uygulanışı
public class WorkTaskNotifier(IHubContext<AppHub, IAppClient> hubContext) : IWorkTaskNotifier
{
    public async Task ApprovalsChangedAsync(IReadOnlyCollection<Guid> userIds, TaskApprovalsChangedMessage message)
    {
        await hubContext.Clients.Users(userIds.Select(id => id.ToString()).ToList()).TaskApprovalsChanged(message);
    }

    public async Task ReviewedAsync(Guid userId, TaskReviewedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).TaskReviewed(message);
    }
}