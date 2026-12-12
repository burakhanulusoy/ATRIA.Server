using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Bir sohbetle ilgili canlı yayını kim alır? Mesaj, yazıyor ve okundu yayınları AYNI kuralı kullanır.
// Not: Özel sohbet için conversation.Members yüklenmiş olmalı.
public static class MessageAudienceBuilder
{
    public static async Task<MessageAudience> ForConversationAsync(
        IUserReadService userReadService, Conversation conversation, Guid companyId, CancellationToken cancellationToken)
    {
        switch (conversation.Type)
        {
            case ConversationType.CompanyChannel:
                return new MessageAudience(companyId, null);    // Bütün şirket

            case ConversationType.DepartmentChannel:
                // Departmandakiler + müdür + İK (her seferinde güncel veriden)
                var userIds = await userReadService.GetDepartmentChannelAudienceAsync(companyId, conversation.DepartmentId!.Value, cancellationToken);
                return new MessageAudience(companyId, userIds);

            default:
                // Özel sohbet: sadece iki üye
                return new MessageAudience(companyId, conversation.Members.Select(m => m.UserId).ToList());
        }
    }

    // Sadece bir kişinin kendi sekmeleri (kanalda "okudum" bilgisi sadece sahibine gider)
    public static MessageAudience OnlyUser(Guid companyId, Guid userId)
    {
        return new MessageAudience(companyId, [userId]);
    }
}