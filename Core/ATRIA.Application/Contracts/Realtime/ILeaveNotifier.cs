namespace ATRIA.Application.Contracts.Realtime;

// İzin modülünün canlı yayın yolu (uygulaması API'de: LeaveNotifier, IHubContext ile).
// Yayın şirketin tamamına DEĞİL, sadece ilgili kişilere gider (talep sahibi, onaylayıcılar, kararı veren).
public interface ILeaveNotifier
{
    Task LeaveRequestChangedAsync(IReadOnlyCollection<Guid> userIds, LeaveRequestChangedMessage message);

    // (YENİ) Sadece bakiyesi değişen kişiye
    Task LeaveBalanceChangedAsync(Guid userId, LeaveBalanceChangedMessage message);
}