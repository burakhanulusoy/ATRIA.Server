using ATRIA.API.Authorization;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// Atria'nın TEK canlı santrali (ofis, mesajlar, ileride bildirimler). Adres: /hubs/app
// Tek hub = tarayıcıda tek WebSocket bağlantısı. Her özellik ayrı hub olsaydı her biri ayrı bağlantı açardı.
// Raporlar: çevrimiçi olma, çevrimdışı olma ve uzaktan geri dönme aktiflik kaydına yazılır (ActivityRecorder).
// Kayıt sadece DEĞİŞİMDE yazılır (ilk sekme açıldı, son sekme kapandı, uzaktan döndü); her hareket yazılmaz.
[Authorize(Policy = Policies.CompanyUser)]
public class AppHub(
    IPresenceStore presenceStore,
    PresenceService presenceService,
    ActivityRecorder activityRecorder) : Hub<IAppClient>
{
    public override async Task OnConnectedAsync()
    {
        var (userId, companyId) = GetIdentity();

        await Groups.AddToGroupAsync(Context.ConnectionId, CompanyGroup(companyId));

        DateTime activeSince = ActiveSince();
        bool cameOnline = await presenceStore.AddConnectionAsync(companyId, userId, Context.ConnectionId);
        if (cameOnline)
        {
            await RecordActiveAsync(companyId, userId, activeSince);

            PresenceStatus status = await GetEffectiveStatusAsync(userId);
            await Clients.Group(CompanyGroup(companyId)).PresenceChanged(new PresenceChangedMessage(userId, status));
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var (userId, companyId) = GetIdentity();

        bool wentOffline = await presenceStore.RemoveConnectionAsync(companyId, userId, Context.ConnectionId);
        if (wentOffline)
        {
            await activityRecorder.RecordAsync(companyId, userId, ActivityState.Offline);

            // Çoğu zaman Çevrimdışı; bugün izinliyse İzinli kalır (izinli kişi çevrimdışıyken de İzinli görünür)
            PresenceStatus status = await GetEffectiveStatusAsync(userId);
            await Clients.Group(CompanyGroup(companyId)).PresenceChanged(new PresenceChangedMessage(userId, status));
        }

        await base.OnDisconnectedAsync(exception);
    }

    // Tarayıcının "buradayım" mesajı. Angular fare/klavye hareketinde EN FAZLA dakikada bir çağırır.
    // Tarayıcıdan çağrılan hub metodu: connection.invoke('ReportActivity')
    public async Task ReportActivity()
    {
        var (userId, companyId) = GetIdentity();

        DateTime activeSince = ActiveSince();

        // Uzaktaydıysa geri döndü: eski durumunu (örneğin Meşgul) şirkete duyur
        bool cameBack = await presenceStore.RecordActivityAsync(companyId, userId);
        if (cameBack)
        {
            await RecordActiveAsync(companyId, userId, activeSince);

            PresenceStatus status = await GetEffectiveStatusAsync(userId);
            await Clients.Group(CompanyGroup(companyId)).PresenceChanged(new PresenceChangedMessage(userId, status));
        }
    }

    public static string CompanyGroup(Guid companyId)
    {
        return $"company:{companyId}";
    }

    // Rapora yazılacak "aktif" anı. Kişi belleğe işlenmeden ÖNCE okunur: hiç hareket etmezse "uzakta" kaydı bellekteki son
    // hareket anıyla yazılır (AwayDetectionService). "Aktif" ondan sonra görünseydi rapor kişiyi uzakta değil aktif sayardı.
    private static DateTime ActiveSince()
    {
        return DateTime.UtcNow.AddMilliseconds(-1);
    }

    private async Task RecordActiveAsync(Guid companyId, Guid userId, DateTime activeSince)
    {
        await activityRecorder.RecordManyAsync([new ActivityChange(companyId, userId, ActivityState.Active, activeSince)]);
    }

    // Kişinin ekrandaki durumu: izin + seçtiği durum (veritabanı) + canlı bilgi (bellek). Hesap PresenceService'te.
    // CancellationToken.None: ayrılma anında bağlantının kendi token'ı zaten iptal edilmiş olur.
    private async Task<PresenceStatus> GetEffectiveStatusAsync(Guid userId)
    {
        return await presenceService.GetStatusAsync(userId, CancellationToken.None);
    }

    private (Guid UserId, Guid CompanyId) GetIdentity()
    {
        string? userIdValue = Context.UserIdentifier;
        string? companyIdValue = Context.User?.FindFirst(ClaimNames.CompanyId)?.Value;

        if (!Guid.TryParse(userIdValue, out Guid userId) || !Guid.TryParse(companyIdValue, out Guid companyId))
        {
            throw new HubException("Oturum bilgisi okunamadı.");
        }

        return (userId, companyId);
    }
}