namespace ATRIA.Application.Contracts.Realtime;

// Zilin canlı yayın yolu (uygulaması API'de: NotificationsNotifier). Sadece bildirimin sahibine gider.
public interface INotificationsNotifier
{
    Task ChangedAsync(Guid userId, NotificationsChangedMessage message);
}