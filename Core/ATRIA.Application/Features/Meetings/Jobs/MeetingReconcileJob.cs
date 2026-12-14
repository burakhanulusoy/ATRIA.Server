using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Jobs;

// Hangfire TEKRARLAYAN işi: 10 dakikada bir (kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs).
// Güvenlik ağı: LiveKit'in webhook'u bir sebeple gelmezse (API o an kapalıydı) veritabanını LiveKit'le eşitler.
//   1) LiveKit'te odası olmayan "sürüyor" toplantı -> AutoClosed (hayalet toplantı kalmasın)
//   2) Odada olmadığı hâlde "bağlı" görünen -> ayrıldı; odada olduğu hâlde "bağlı değil" görünen -> bağlandı
//   3) Yönetici 60 saniyeden uzun süredir odada yok ve odada başkası var -> yöneticilik sıradakine (kaçan gecikmeli iş)
// Webhook'lar normal çalışıyorsa bu iş hiçbir şey değiştirmez.
public class MeetingReconcileJob(
    IMeetingReadService meetingReadService,
    ILiveKitService liveKit,
    IServiceScopeFactory scopeFactory,
    ILogger<MeetingReconcileJob> logger)
{
    // Yeni olan değişikliklere dokunma payı: LiveKit'ten liste alınırken gelen bir webhook'la çakışmasın
    private static readonly TimeSpan SafetyMargin = TimeSpan.FromSeconds(30);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<LiveMeetingRef> meetings = await meetingReadService.GetAllLiveMeetingsAsync(cancellationToken);
        if (meetings.Count == 0)
        {
            return;
        }

        // LiveKit'e ulaşılamazsa hata fırlar ve HİÇBİR toplantıya dokunulmaz ("oda yok" sanılıp kapatılmasın)
        DateTime snapshotAt = DateTime.UtcNow;
        IReadOnlyDictionary<string, IReadOnlySet<Guid>> rooms = await liveKit.GetActiveRoomsAsync(cancellationToken);

        foreach (LiveMeetingRef meetingRef in meetings)
        {
            // Bir toplantıdaki hata diğerlerini durdurmasın
            try
            {
                rooms.TryGetValue(MeetingRoomNames.For(meetingRef.MeetingId), out IReadOnlySet<Guid>? usersInRoom);

                await scopeFactory.RunForCompanyAsync(meetingRef.CompanyId, async services =>
                {
                    await ReconcileAsync(services, meetingRef.MeetingId, usersInRoom, snapshotAt, cancellationToken);
                });
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Toplantı LiveKit'le eşitlenemedi. Toplantı: {MeetingId}", meetingRef.MeetingId);
            }
        }
    }

    // usersInRoom null: LiveKit'te bu toplantının odası yok
    private async Task ReconcileAsync(IServiceProvider services, Guid meetingId, IReadOnlySet<Guid>? usersInRoom, DateTime snapshotAt, CancellationToken cancellationToken)
    {
        IRepository<Meeting> meetingRepository = services.GetRequiredService<IRepository<Meeting>>();
        MeetingCloser meetingCloser = services.GetRequiredService<MeetingCloser>();
        MeetingOwnershipService ownership = services.GetRequiredService<MeetingOwnershipService>();
        MeetingNotificationService notifications = services.GetRequiredService<MeetingNotificationService>();
        IUnitOfWork unitOfWork = services.GetRequiredService<IUnitOfWork>();

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        if (meeting is null || meeting.Status != MeetingStatus.Live)
        {
            return;
        }

        DateTime safeBefore = snapshotAt - SafetyMargin;

        // 1) Odası yok: hayalet toplantı. Yeni açılmış olana dokunma (oda kayıttan önce açılır, yine de pay bırak).
        if (usersInRoom is null)
        {
            if (meeting.StartedAt < safeBefore)
            {
                logger.LogWarning("LiveKit'te odası olmayan toplantı kapatıldı. Toplantı: {MeetingId}", meetingId);
                await meetingCloser.CloseAsync(meeting, MeetingEndReason.AutoClosed, snapshotAt, cancellationToken);
            }
            return;
        }

        // 2) Bağlantı durumlarını odayla eşitle (son 30 saniyede değişenlere dokunma: webhook'u yolda olabilir)
        var changedIds = new List<Guid>();
        foreach (MeetingParticipant participant in meeting.Participants)
        {
            bool isInRoom = usersInRoom.Contains(participant.UserId);

            if (participant.IsConnected && !isInRoom && (participant.LastJoinedAt ?? DateTime.MinValue) < safeBefore)
            {
                if (MeetingConnections.MarkLeft(participant, snapshotAt))
                {
                    changedIds.Add(participant.UserId);
                }
            }
            else if (!participant.IsConnected && isInRoom && participant.Status == MeetingParticipantStatus.Admitted
                     && (participant.LastLeftAt ?? DateTime.MinValue) < safeBefore)
            {
                if (MeetingConnections.MarkJoined(participant, snapshotAt))
                {
                    changedIds.Add(participant.UserId);
                }
            }
        }

        if (changedIds.Count > 0)
        {
            logger.LogWarning("Toplantıda {Count} kişinin bağlantı durumu LiveKit'le düzeltildi. Toplantı: {MeetingId}", changedIds.Count, meetingId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await notifications.MeetingsChangedAsync(meeting);
            await notifications.PresenceChangedAsync(meeting.CompanyId, changedIds);
        }

        // 3) Kaçan "yönetici dönmedi" işi
        MeetingParticipant? owner = meeting.Participants.FirstOrDefault(p => p.UserId == meeting.OwnerId);
        DateTime ownerAwaySince = owner?.LastLeftAt ?? meeting.StartedAt;
        if (owner is not null && !owner.IsConnected
            && ownerAwaySince < snapshotAt.AddSeconds(-MeetingLimits.OwnerReturnGraceSeconds))
        {
            await ownership.HandOverAsync(meeting, MeetingOwnerChangeReason.OwnerDisconnected, cancellationToken);
        }
    }
}