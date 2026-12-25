using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantıyı bitiren TEK yer. İki yoldan çağrılır:
//   Yönetici "Herkes için bitir" dedi (EndMeetingHandler)        -> EndedByOwner
//   Oda 5 dakika boş kaldı, LiveKit kapattı (webhook, temizlik)   -> AutoClosed
// İkisinde de aynı şeyler olur: kayıt bitti olarak işaretlenir, bağlı kalanların süresi kapatılır,
// kabul edilmiş görevler kişilere düşer, toplantı sohbeti kalıcı silinir, not alma kapanır, ekranlar ve "Toplantıda" durumları güncellenir.
public class MeetingCloser(
    IMeetingMessageStore messageStore,
    IRepository<WorkTask> taskRepository,
    WorkTaskHistoryWriter history,
    MeetingNotificationService notifications,
    AssistantMessenger assistant,
    MeetingNotesControl notes,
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
        int cancelledTaskCount = await SettleTasksAsync(meeting, endedAt);

        // Görevler ve toplantı TEK kayıtta: biri yazılıp diğeri yarım kalmaz
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Toplantı sohbeti sadece toplantı sürerken yaşar (proje kuralı, 14 Aralık 2026): bitince HER türde kalıcı silinir,
        // tutanakta da yoktur. Kayıt bittikten SONRA: silme hata verirse toplantı yine biter; hata loga yazılır.
        try
        {
            await messageStore.DeleteAllAsync(meeting.Id, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı sohbeti silinemedi. Toplantı: {MeetingId}", meeting.Id);
        }


        await notes.CloseAsync(meeting, cancellationToken);
        await notifications.MeetingEndedAsync(meeting);
        await notifications.InvitationsMissedAsync(meeting);
        await notifications.MeetingsChangedAsync(meeting);
        await notifications.PresenceChangedAsync(meeting.CompanyId, disconnectedIds);
        if (cancelledTaskCount > 0)
        {
            // Kalıcı mesaj: yönetici o an çevrimiçi olmasa da görür
            await assistant.SendAsync(meeting.CompanyId, meeting.OwnerId, AssistantMessageKind.MeetingTasksCancelled,
                AssistantTexts.MeetingTasksCancelled(meeting, cancelledTaskCount));
        }

        return true;
    }

    // Toplantı görevlerinin son hâli (14 Aralık 2026 kararları):
    //   Kabul edilmiş -> kişiye düşer (ReleasedAt): Görevlerim'de görünür, artık değiştirilemez.
    //                    Yanıtlanmamış iptal isteği varsa geçersiz olur, görev yine kişiye düşer.
    //   Yanıt bekleyen ve reddedilmiş -> iptal ("toplantı otomatik kapandı, yanıt alınamadı").
    //     Yöneticinin bitirmesinde bunlar zaten olamaz (EndMeetingHandler engeller); sadece otomatik kapanmada kalır.
    // Cevap: iptal olan görev sayısı (yöneticiye bildirim için).
    private async Task<int> SettleTasksAsync(Meeting meeting, DateTime endedAt)
    {
        List<WorkTask> openTasks = await taskRepository.GetWhereAsync(t =>
            t.MeetingId == meeting.Id
            && (t.MeetingState == MeetingTaskState.Pending
                || t.MeetingState == MeetingTaskState.Accepted
                || t.MeetingState == MeetingTaskState.Rejected));

        int cancelledCount = 0;
        foreach (WorkTask task in openTasks)
        {
            if (task.MeetingState == MeetingTaskState.Accepted)
            {
                if (task.CancelRequestReason is not null)
                {
                    task.CancelRequestReason = null;
                    history.Record(task, WorkTaskAction.CancelDeclined, null, "Toplantı bitti, iptal isteği yanıtlanmadı");
                }

                task.ReleasedAt = endedAt;
            }
            else
            {
                task.MeetingState = MeetingTaskState.Cancelled;
                history.Record(task, WorkTaskAction.AutoCancelled, null, "Toplantı otomatik kapandı, yanıt alınamadı");
                cancelledCount++;
            }

            taskRepository.Update(task);   // Takip edilmeyen kayıt (GetWhereAsync): güncelleme açıkça bildirilir
        }

        return cancelledCount;
    }
}