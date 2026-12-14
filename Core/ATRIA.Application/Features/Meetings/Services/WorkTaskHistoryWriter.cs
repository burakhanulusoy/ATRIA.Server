using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantı görevinin geçmişine satır ekleyen TEK yer (tutanak ve raporlar buradan okur).
// Toplantı sürerken (ver, onayla, reddet...) ve sonrasında (Yaptım, onay, iade) aynı tabloya yazılır.
// Kayıt bu noktada yazılmaz: handler'ın SaveChanges'i görev değişikliğiyle birlikte tek seferde yazar.
public class WorkTaskHistoryWriter(IRepository<WorkTaskHistory> historyRepository)
{
    // Sistem işlemlerinde (toplantı otomatik kapandı) işlemi yapan yoktur
    private const string SystemActorName = "Sistem";

    // Toplantı içindeki işlemler (işlemi yapan MeetingViewer; null = sistem)
    public void Record(WorkTask task, WorkTaskAction action, MeetingViewer? actor, string? note = null)
    {
        Record(task, action, actor?.UserId, actor?.FullName ?? SystemActorName, note);
    }

    // Toplantıdan sonraki işlemler (Görevlerim: Yaptım, geri alma, onay, iade)
    public void Record(WorkTask task, WorkTaskAction action, Guid? actorId, string actorName, string? note = null)
    {
        historyRepository.Add(new WorkTaskHistory
        {
            CompanyId = task.CompanyId,
            WorkTaskId = task.Id,
            Action = action,
            ActorId = actorId,
            ActorName = actorName,
            Note = note
        });
    }
}