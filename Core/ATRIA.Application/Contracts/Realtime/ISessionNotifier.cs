namespace ATRIA.Application.Contracts.Realtime;

// Kişinin oturumları değişti (şifre değişti, sıfırlandı, hesap kapandı): bütün açık sekmelerine SessionsChanged gider.
// Uygulaması API'de (SessionNotifier, IHubContext ile).
public interface ISessionNotifier
{
    Task SessionsChangedAsync(Guid userId);

    // Bir kişi hesabını güvenliğe aldı (Profilim P8): İK'lara ve müdüre AccountSecured gider; Angular Kişiler'i yeniler
    Task AccountSecuredAsync(IReadOnlyCollection<Guid> recipientIds, Guid securedUserId);
}