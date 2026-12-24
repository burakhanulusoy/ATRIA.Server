namespace ATRIA.Application.Contracts.Realtime;

// Toplantı modülünün canlı yayın yolu (uygulaması API'de: MeetingNotifier, IHubContext ile).
// Kimin neyi alacağına MeetingNotificationService karar verir; burası sadece gönderir.
public interface IMeetingNotifier
{
    // Şirketin tamamına (gizli olmayan toplantılar için)
    Task MeetingsChangedForCompanyAsync(Guid companyId, MeetingsChangedMessage message);

    // Sadece bu kişilere (gizli toplantı: davetliler)
    Task MeetingsChangedForUsersAsync(IReadOnlyCollection<Guid> userIds, MeetingsChangedMessage message);

    Task InvitationAsync(IReadOnlyCollection<Guid> userIds, MeetingInvitationMessage message);
    Task JoinRequestedAsync(IReadOnlyCollection<Guid> userIds, MeetingJoinRequestedMessage message);
    Task JoinRequestDecidedAsync(IReadOnlyCollection<Guid> userIds, MeetingJoinRequestDecidedMessage message);
    Task InvitationDeclinedAsync(Guid userId, MeetingInvitationDeclinedMessage message);


    Task EndedAsync(IReadOnlyCollection<Guid> userIds, MeetingEndedMessage message);
    Task RemovedAsync(Guid userId, MeetingRemovedMessage message);
    Task UnmuteRequestedAsync(Guid userId, MeetingUnmuteRequestedMessage message);
    Task ChatMessageAsync(IReadOnlyCollection<Guid> userIds, MeetingChatMessage message);


    Task OwnerChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingOwnerChangedMessage message);
    Task TasksChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingTasksChangedMessage message);

    Task NotesChangedAsync(IReadOnlyCollection<Guid> userIds, MeetingNotesChangedMessage message);

}