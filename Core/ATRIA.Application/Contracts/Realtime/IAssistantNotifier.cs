namespace ATRIA.Application.Contracts.Realtime;

// Atria Asistan'ın canlı yayın yolu (uygulaması API'de: AssistantNotifier). Sadece sohbetin sahibine gider.
public interface IAssistantNotifier
{
    Task ChangedAsync(Guid userId, AssistantChangedMessage message);
}