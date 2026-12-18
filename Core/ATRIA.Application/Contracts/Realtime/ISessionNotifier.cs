namespace ATRIA.Application.Contracts.Realtime;

// Kişinin oturumları değişti (şifre değişti, sıfırlandı, hesap kapandı): bütün açık sekmelerine SessionsChanged gider.
// Uygulaması API'de (SessionNotifier, IHubContext ile).
public interface ISessionNotifier
{
    Task SessionsChangedAsync(Guid userId);
}