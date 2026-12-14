namespace ATRIA.Application.Contracts.Realtime;

// Görev onayının canlı yayın yolu (uygulaması API'de: WorkTaskNotifier, IHubContext ile).
// Kimin neyi alacağına WorkTaskNotificationService karar verir; burası sadece gönderir.
public interface IWorkTaskNotifier
{
    Task ApprovalsChangedAsync(IReadOnlyCollection<Guid> userIds, TaskApprovalsChangedMessage message);
    Task ReviewedAsync(Guid userId, TaskReviewedMessage message);
}