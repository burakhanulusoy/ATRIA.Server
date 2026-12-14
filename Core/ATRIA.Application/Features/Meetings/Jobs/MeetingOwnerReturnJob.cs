using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Jobs;

// Hangfire GECİKMELİ işi: yöneticinin bağlantısı koptuktan 60 saniye sonra BİR KEZ çalışır
// (zamanlayan: ProcessLiveKitWebhookHandler, IMeetingJobScheduler ile).
// Yönetici hâlâ dönmediyse yöneticilik sıradaki kişiye geçer (kural: MeetingPolicy.PickNextOwner).
//
// İş çalıştığında durum değişmiş olabilir; o zaman hiçbir şey yapmaz:
//   toplantı bitti, yöneticilik zaten el değiştirdi, yönetici geri döndü,
//   ya da dönüp TEKRAR koptu (LastLeftAt farklı: o kopuşun kendi işi zamanlandı).
public class MeetingOwnerReturnJob(
    IBackgroundCompanyScope companyScope,
    IRepository<Meeting> meetingRepository,
    MeetingOwnershipService ownership,
    ILogger<MeetingOwnerReturnJob> logger)
{
    public async Task RunAsync(Guid companyId, Guid meetingId, Guid ownerId, DateTime leftAt, CancellationToken cancellationToken)
    {
        // Token yok: sorgular bu şirketin kapsamında çalışsın (webhook'taki gibi)
        companyScope.Enter(companyId);

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        if (meeting is null || meeting.Status != MeetingStatus.Live || meeting.OwnerId != ownerId)
        {
            return;
        }

        MeetingParticipant? owner = meeting.Participants.FirstOrDefault(p => p.UserId == ownerId);
        if (owner is null || owner.IsConnected || owner.LastLeftAt != leftAt)
        {
            return;
        }

        Guid? newOwnerId = await ownership.HandOverAsync(meeting, MeetingOwnerChangeReason.OwnerDisconnected, cancellationToken);
        logger.LogInformation("Yönetici dönmedi, yöneticilik devredildi. Toplantı: {MeetingId}, yeni yönetici: {NewOwnerId}", meetingId, newOwnerId);
    }
}