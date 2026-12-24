using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.WorkTasks.Services;

// Görev onayı bildirimleri: ekranı yenileyen canlı sinyal ve Atria Asistan'dan kalıcı mesaj.
// Kayıt bu noktada veritabanına yazılmıştır: bildirim hata verirse işlem geri alınmaz, loga yazılır.
public class WorkTaskNotificationService(
    IWorkTaskNotifier notifier,
    TaskApprovalMessenger approvalMessenger,
    AssistantMessenger assistant,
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

        await approvalMessenger.SyncAsync(task, approverIds);
    }

    // Görevin sahibine: onaylandı ya da iade edildi. Asistan sadece iadeyi yazar: onayda yapılacak bir şey yok.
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

        if (!approved)
        {
            await assistant.SendAsync(task.CompanyId, task.AssigneeId, AssistantMessageKind.TaskReturned,
                AssistantTexts.TaskReturned(task, reviewerName, note ?? string.Empty));
        }
    }
}