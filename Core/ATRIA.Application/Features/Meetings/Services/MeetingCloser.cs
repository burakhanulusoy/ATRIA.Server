using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantıyı bitiren TEK yer. İki yoldan çağrılır:
//   Yönetici "Herkes için bitir" dedi (EndMeetingHandler)  -> EndedByOwner
//   Oda 5 dakika boş kaldı, LiveKit kapattı (webhook)       -> AutoClosed
// İkisinde de aynı şeyler olur: kayıt bitti olarak işaretlenir, bağlı kalanların süresi kapatılır,
// gizli toplantının sohbeti kalıcı silinir, ekranlar ve "Toplantıda" durumları güncellenir.
public class MeetingCloser(
    IMeetingMessageStore messageStore,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ILogger<MeetingCloser> logger)
{
    // meeting: katılımcılarıyla birlikte ve TAKİP EDİLEREK yüklenmiş olmalı (GetByIdAsync(id, m => m.Participants)).
    // Toplantı zaten bittiyse hiçbir şey yapmaz ve false döner (iki yol aynı anda gelirse ikincisi).
    public async Task<bool> CloseAsync(Meeting meeting, MeetingEndReason reason, DateTime endedAt, CancellationToken cancellationToken = default)
    {
        if (meeting.Status != MeetingStatus.Live)
        {
            return false;
        }

        meeting.Status = MeetingStatus.Ended;
        meeting.EndedAt = endedAt;
        meeting.EndReason = reason;

        // Hâlâ bağlı görünenlerin süresini kapat (ayrılma webhook'ları sonra gelirse etkisiz kalır)
        var disconnectedIds = new List<Guid>();
        foreach (MeetingParticipant participant in meeting.Participants)
        {
            if (MeetingConnections.MarkLeft(participant, endedAt))
            {
                disconnectedIds.Add(participant.UserId);
            }
        }

        // Cevaplanmamış davetler ve bekleme odasındakiler olduğu gibi kalır: geçmişte "davet edildi, katılmadı" görünür.
        // 5. adımda buraya: kabul edilmiş görevler kişilere düşer, cevaplanmamış ve reddedilmişler iptal olur.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Gizli toplantının sohbeti kaydedilmez (proje kuralı). Kayıt bittikten SONRA: silme hata verirse toplantı
        // yine biter; hata loga yazılır ve satırlar elle temizlenebilir.
        if (meeting.Type == MeetingType.Secret)
        {
            try
            {
                await messageStore.DeleteAllAsync(meeting.Id, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Gizli toplantının sohbeti silinemedi. Toplantı: {MeetingId}", meeting.Id);
            }
        }

        await notifications.MeetingEndedAsync(meeting);
        await notifications.MeetingsChangedAsync(meeting);
        await notifications.PresenceChangedAsync(meeting.CompanyId, disconnectedIds);

        return true;
    }
}