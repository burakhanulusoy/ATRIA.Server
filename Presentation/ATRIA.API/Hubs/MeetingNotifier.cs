using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// IMeetingNotifier'ın SignalR ile uygulanışı.
// Clients.Group(şirket): şirketteki herkes. Clients.Users(...): sadece bu kişiler (bütün açık sekmeleriyle).
public class MeetingNotifier(IHubContext<AppHub, IAppClient> hubContext) : IMeetingNotifier
{
    public async Task MeetingsChangedForCompanyAsync(Guid companyId, MeetingsChangedMessage message)
    {
        await hubContext.Clients.Group(AppHub.CompanyGroup(companyId)).MeetingsChanged(message);
    }

    public async Task MeetingsChangedForUsersAsync(IReadOnlyCollection<Guid> userIds, MeetingsChangedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingsChanged(message);
    }

    public async Task InvitationAsync(IReadOnlyCollection<Guid> userIds, MeetingInvitationMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingInvitation(message);
    }

    public async Task JoinRequestedAsync(IReadOnlyCollection<Guid> userIds, MeetingJoinRequestedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingJoinRequested(message);
    }

    public async Task JoinRequestDecidedAsync(IReadOnlyCollection<Guid> userIds, MeetingJoinRequestDecidedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingJoinRequestDecided(message);
    }

    public async Task InvitationDeclinedAsync(Guid userId, MeetingInvitationDeclinedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).MeetingInvitationDeclined(message);
    }

    private static List<string> ToIds(IReadOnlyCollection<Guid> userIds)
    {
        return userIds.Select(id => id.ToString()).ToList();
    }

    public async Task EndedAsync(IReadOnlyCollection<Guid> userIds, MeetingEndedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingEnded(message);
    }

    public async Task RemovedAsync(Guid userId, MeetingRemovedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).MeetingRemoved(message);
    }

    public async Task UnmuteRequestedAsync(Guid userId, MeetingUnmuteRequestedMessage message)
    {
        await hubContext.Clients.User(userId.ToString()).MeetingUnmuteRequested(message);
    }

    public async Task ChatMessageAsync(IReadOnlyCollection<Guid> userIds, MeetingChatMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingChatMessageCreated(message);
    }


    public async Task OwnerChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingOwnerChangedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingOwnerChanged(message);
    }

    public async Task TasksChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingTasksChangedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingTasksChanged(message);
    }


    public async Task NotesChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingNotesChangedMessage message)
    {
        await hubContext.Clients.Users(ToIds(userIds)).MeetingNotesChanged(message);
    }

}