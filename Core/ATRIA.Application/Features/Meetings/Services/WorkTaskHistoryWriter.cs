using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantı görevinin geçmişine satır ekleyen TEK yer (tutanak buradan okur).
// Kayıt bu noktada yazılmaz: handler'ın SaveChanges'i görev değişikliğiyle birlikte tek seferde yazar.
public class WorkTaskHistoryWriter(IRepository<WorkTaskHistory> historyRepository)
{
    // Sistem işlemlerinde (toplantı otomatik kapandı) işlemi yapan yoktur
    private const string SystemActorName = "Sistem";

    public void Record(WorkTask task, WorkTaskAction action, MeetingViewer? actor, string? note = null)
    {
        historyRepository.Add(new WorkTaskHistory
        {
            CompanyId = task.CompanyId,
            WorkTaskId = task.Id,
            Action = action,
            ActorId = actor?.UserId,
            ActorName = actor?.FullName ?? SystemActorName,
            Note = note
        });
    }
}