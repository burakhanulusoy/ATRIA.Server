using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.WorkTasks.Services;

// Görev onayı bildirimleri. Kayıt bu noktada veritabanına yazılmıştır: bildirim hata verirse işlem geri alınmaz,
// loga yazılır (ekran zaten API'den güncel veriyi okur). Atria Asistan gelince bu bildirimler oraya da düşecek.
public class WorkTaskNotificationService(
    IWorkTaskNotifier notifier,
    ILogger<WorkTaskNotificationService> logger)
{
    // Onaylayıcıların "Onay bekleyen görevler" listesi değişti
    public async Task ApprovalsChangedAsync(WorkTask task, IReadOnlyCollection<Guid> approverIds)
    {
        if (approverIds.Count == 0)
        {
            return;
        }

        try
        {
            await notifier.ApprovalsChangedAsync(approverIds, new TaskApprovalsChangedMessage(task.Id));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Onay listesi bildirimi gönderilemedi. Görev: {TaskId}", task.Id);
        }
    }

    // Görevin sahibine: onaylandı ya da iade edildi
    public async Task ReviewedAsync(WorkTask task, bool approved, string? note, string reviewerName)
    {
        try
        {
            await notifier.ReviewedAsync(task.AssigneeId, new TaskReviewedMessage(task.Id, task.Title, approved, note, reviewerName));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Görev onay sonucu bildirimi gönderilemedi. Görev: {TaskId}", task.Id);
        }
    }
}