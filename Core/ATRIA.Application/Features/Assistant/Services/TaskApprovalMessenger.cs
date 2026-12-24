using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Assistant.Services;

// "Ahmet 5 görevi bitirdi, senin onayını bekliyor". Onaylayıcı mesajı okuyana kadar aynı kişinin görevleri tek mesajda toplanır.
// Görev onaydan çıkınca (kişi geri aldı, başka onaylayıcı karar verdi) okunmamış mesajdan da çıkar. Okunmuş mesaja dokunulmaz.
public class TaskApprovalMessenger(
    IAssistantMessageStore store,
    AssistantMessageCodec codec,
    AssistantMessenger messenger,
    IUserReadService userReadService,
    IUnitOfWork unitOfWork,
    ILogger<TaskApprovalMessenger> logger)
{
    // Görevin yeni hâli kaydedildikten sonra çağrılır
    public async Task SyncAsync(WorkTask task, IReadOnlyCollection<Guid> approverIds)
    {
        foreach (Guid approverId in approverIds)
        {
            try
            {
                if (task.Status == WorkTaskStatus.AwaitingApproval)
                {
                    await AddTaskAsync(task, approverId);
                }
                else
                {
                    await RemoveTaskAsync(task, approverId);
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Asistan'ın onay mesajı güncellenemedi. Görev: {TaskId}, onaylayan: {UserId}", task.Id, approverId);
            }
        }
    }

    private async Task AddTaskAsync(WorkTask task, Guid approverId)
    {
        if (!await store.CanReceiveAsync(task.CompanyId, approverId))
        {
            return;
        }

        string assigneeName = await GetNameAsync(task);
        AssistantMessage? waiting = await FindWaitingAsync(task, approverId);
        AssistantMessage? message = null;

        // Eskisi silinip yenisi yazılır: birleşen mesaj sohbetin en altında ve şu anki saatle görünsün
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            bool isReplaced = waiting is not null && await store.DeleteIfUnreadAsync(waiting.Id);
            List<AssistantLine> lines = isReplaced ? OtherTasks(waiting!, task.Id) : [];
            lines.Add(new AssistantLine(task.Title, TaskId: task.Id));

            message = codec.Create(task.CompanyId, approverId, AssistantMessageKind.TaskAwaitingApproval,
                AssistantTexts.TasksAwaitingApproval(assigneeName, lines));
            message.AboutUserId = task.AssigneeId;
            await store.AddAndSaveAsync(message);
        });

        await messenger.PublishAsync(approverId, message);
    }

    private async Task RemoveTaskAsync(WorkTask task, Guid approverId)
    {
        AssistantMessage? waiting = await FindWaitingAsync(task, approverId);
        if (waiting is null || codec.Read(waiting).Lines?.Any(l => l.TaskId == task.Id) != true)
        {
            return;
        }

        List<AssistantLine> lines = OtherTasks(waiting, task.Id);
        if (lines.Count == 0)
        {
            await store.DeleteIfUnreadAsync(waiting.Id);
        }
        else
        {
            AssistantContent content = AssistantTexts.TasksAwaitingApproval(await GetNameAsync(task), lines);
            await store.UpdateContentIfUnreadAsync(waiting.Id, codec.Write(content, approverId));
        }

        await messenger.PublishAsync(approverId, newMessage: null);
    }

    private async Task<AssistantMessage?> FindWaitingAsync(WorkTask task, Guid approverId)
    {
        return await store.FindUnreadAsync(approverId, AssistantMessageKind.TaskAwaitingApproval, task.AssigneeId);
    }

    private List<AssistantLine> OtherTasks(AssistantMessage message, Guid taskId)
    {
        return (codec.Read(message).Lines ?? []).Where(l => l.TaskId != taskId).ToList();
    }

    private async Task<string> GetNameAsync(WorkTask task)
    {
        IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(task.CompanyId, [task.AssigneeId]);
        return cards.Count > 0 ? $"{cards[0].FirstName} {cards[0].LastName}" : "Ekibinden biri";
    }
}