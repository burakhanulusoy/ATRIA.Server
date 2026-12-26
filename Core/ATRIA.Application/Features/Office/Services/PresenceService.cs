using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Office.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Office.Services;

// Ekrandaki durumun hesaplandığı ve ofise duyurulduğu yer.
// Beş bilgiyi birleştirir: bugün izinli mi, toplantıda mı, görüşmede mi (veritabanı), bağlı mı / uzakta mı (IPresenceStore),
// kendi seçtiği durum (veritabanı).
// Kural sırası PresenceRules'ta; burası sadece bilgileri toplar.
//
// Kim kullanır? Hub (bağlandı, ayrıldı, geri döndü), Uzakta görevi, izin onay/iptal/kısaltma, gece işi
// toplantılar (odaya girdi/çıktı, toplantı bitti) ve birebir aramalar (görüşme açıldı, bitti).
public class PresenceService(
    UserManager<AppUser> userManager,
    IUserReadService userReadService,
    IMeetingReadService meetingReadService,
        ICallReadService callReadService,
    ILeaveReadService leaveReadService,
    IPresenceStore presenceStore,
    IOfficeNotifier officeNotifier,
    ILogger<PresenceService> logger)
{
    // Bugün (Türkiye saati) onaylı tam gün izinde olanlar. userIds null ise şirketin tamamı.
    public async Task<IReadOnlySet<Guid>> GetUsersOnLeaveTodayAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        return await leaveReadService.GetUsersOnLeaveAsync(companyId, LeaveRules.TodayInTurkey(), userIds, cancellationToken);
    }

    // Şu an süren bir toplantının odasına bağlı olanlar ("Toplantıda"). userIds null ise şirketin tamamı.
    public async Task<IReadOnlySet<Guid>> GetUsersInMeetingAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        return await meetingReadService.GetUsersInMeetingAsync(companyId, userIds, cancellationToken);
    }

    // Şu an süren bir birebir görüşmede olanlar ("Görüşmede"). Çalan arama sayılmaz. userIds null ise şirketin tamamı.
    public async Task<IReadOnlySet<Guid>> GetUsersInCallAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        return await callReadService.GetUsersInCallAsync(companyId, userIds, cancellationToken);
    }

    // Tek kişinin ekrandaki durumu
    public async Task<PresenceStatus> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        PresenceStatus chosen = user?.ChosenStatus ?? PresenceStatus.Available;
        UserPresence presence = new(false, false);

        bool isOnLeave = false;
        bool isInMeeting = false;
        bool isInCall = false;
        if (user?.CompanyId is not null)
        {
            presence = await presenceStore.GetUserPresenceAsync(user.CompanyId.Value, userId);

            IReadOnlySet<Guid> onLeave = await GetUsersOnLeaveTodayAsync(user.CompanyId.Value, [userId], cancellationToken);
            isOnLeave = onLeave.Contains(userId);

            IReadOnlySet<Guid> inMeeting = await GetUsersInMeetingAsync(user.CompanyId.Value, [userId], cancellationToken);
            isInMeeting = inMeeting.Contains(userId);

            IReadOnlySet<Guid> inCall = await GetUsersInCallAsync(user.CompanyId.Value, [userId], cancellationToken);
            isInCall = inCall.Contains(userId);
        }

        return PresenceRules.GetEffectiveStatus(isOnLeave, presence.IsOnline, isInMeeting, isInCall, presence.IsAway, chosen);
    }

    // Verilen kişilerin GÜNCEL durumunu hesaplar ve şirkete yayınlar.
    // Ofiste olmayanlar (taslak, kapalı hesap) atlanır.
    public async Task BroadcastAsync(Guid companyId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return;
        }

        IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(companyId, userIds, cancellationToken);
        IReadOnlySet<Guid> onLeave = await GetUsersOnLeaveTodayAsync(companyId, userIds, cancellationToken);
        IReadOnlySet<Guid> inMeeting = await GetUsersInMeetingAsync(companyId, userIds, cancellationToken);
        IReadOnlySet<Guid> inCall = await GetUsersInCallAsync(companyId, userIds, cancellationToken);
        IReadOnlyDictionary<Guid, bool> onlineUsers = await presenceStore.GetOnlineUsersAsync(companyId);

        foreach (UserCardRow card in cards)
        {
            if (card.Status != AccountStatus.Active && card.Status != AccountStatus.PendingFirstLogin)
            {
                continue;
            }

            bool isOnline = onlineUsers.TryGetValue(card.Id, out bool isAway);
            PresenceStatus status = PresenceRules.GetEffectiveStatus(
     onLeave.Contains(card.Id), isOnline, inMeeting.Contains(card.Id), inCall.Contains(card.Id), isAway, card.ChosenStatus);

            await officeNotifier.PresenceChangedAsync(companyId, card.Id, status);
        }
    }

    // İzin onaylandı, iptal edildi ya da kısaltıldı: BUGÜNÜ etkiliyorsa sahibinin durumunu hemen yayınla.
    // previousEndDate: kısaltmada eski bitiş tarihi (bugünü kapsayan izin, dünde bitecek şekilde kısaltılmış olabilir).
    // Yarım gün izin durumu değiştirmez (kişi günün diğer yarısında çalışıyor).
    //
    // Kayıt bu noktada veritabanına yazılmıştır. Yayında hata olursa işlem geri alınmaz, hata loga yazılır;
    // ofis, sayfa yenilenince zaten doğru durumu gösterir.
    public async Task BroadcastLeaveOwnerAsync(LeaveRequest leave, DateOnly? previousEndDate = null, CancellationToken cancellationToken = default)
    {
        DateOnly today = LeaveRules.TodayInTurkey();
        DateOnly lastDay = previousEndDate is not null && previousEndDate > leave.EndDate ? previousEndDate.Value : leave.EndDate;

        bool touchesToday = leave.HalfDay is null && leave.StartDate <= today && lastDay >= today;
        if (!touchesToday)
        {
            return;
        }

        try
        {
            await BroadcastAsync(leave.CompanyId, [leave.UserId], cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "İzin sonrası durum yayını yapılamadı. Talep: {LeaveRequestId}", leave.Id);
        }
    }
}