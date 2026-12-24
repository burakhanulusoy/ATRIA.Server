using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Assistant.Services;

// Diğer modüllerin Asistan'dan mesaj gönderdiği yer. Asıl iş (onay, toplantının kapanması) o an kaydedilmiştir:
// mesaj gönderilemezse iş geri alınmaz, loga yazılır.
public class AssistantMessenger(
    IAssistantMessageStore store,
    AssistantMessageCodec codec,
    IAssistantNotifier notifier,
    IUserReadService userReadService,
    ILogger<AssistantMessenger> logger)
{
    public async Task SendAsync(Guid companyId, Guid userId, AssistantMessageKind kind, AssistantContent content)
    {
        try
        {
            if (!await store.CanReceiveAsync(companyId, userId))
            {
                return;
            }

            AssistantMessage message = codec.Create(companyId, userId, kind, content);
            await store.AddAndSaveAsync(message);
            await PublishAsync(userId, message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Asistan mesajı gönderilemedi. Kişi: {UserId}, tür: {Kind}", userId, kind);
        }
    }

    // Şirketin aktif müdürlerine
    public async Task SendToManagersAsync(Guid companyId, AssistantMessageKind kind, AssistantContent content)
    {
        try
        {
            foreach (UserContactRow manager in await userReadService.GetActiveUsersInRoleAsync(companyId, RoleNames.Manager))
            {
                await SendAsync(companyId, manager.Id, kind, content);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Müdüre Asistan mesajı gönderilemedi. Şirket: {CompanyId}, tür: {Kind}", companyId, kind);
        }
    }

    // Kişinin bütün sekmelerine. newMessage boşsa yeni mesaj yok: okundu, temizlendi ya da bir mesaj değişti.
    public async Task PublishAsync(Guid userId, AssistantMessage? newMessage)
    {
        int unreadCount = await store.CountUnreadAsync(userId);
        AssistantContent? content = newMessage is null ? null : codec.Read(newMessage);

        await notifier.ChangedAsync(userId, new AssistantChangedMessage(unreadCount, content?.Title, content?.Text));
    }
}