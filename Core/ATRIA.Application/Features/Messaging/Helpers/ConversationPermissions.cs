using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Kim hangi sohbeti okur, kim yazar? TEK yer. Bütün handler'lar buradan sorar.
// Not: Özel sohbet kontrolü için conversation.Members yüklenmiş olmalı (Include).
public static class ConversationPermissions
{
    public static bool CanRead(Conversation conversation, MessagingViewer viewer)
    {
        switch (conversation.Type)
        {
            case ConversationType.CompanyChannel:
                return true;    // Şirketteki herkes okur (şirket filtresi zaten başka şirketi eliyor)

            case ConversationType.DepartmentChannel:
                return viewer.IsCompanyAdmin || conversation.DepartmentId == viewer.DepartmentId;

            case ConversationType.Direct:
                // Sadece iki üye. Müdür ve İK dahil kimse başkasının özel sohbetini okuyamaz.
                return conversation.Members.Any(m => m.UserId == viewer.UserId);

            default:
                return false;
        }
    }

    public static bool CanWrite(Conversation conversation, MessagingViewer viewer)
    {
        switch (conversation.Type)
        {
            case ConversationType.CompanyChannel:
                return viewer.IsCompanyAdmin;    // Duyuru kanalına sadece müdür ve İK yazar

            case ConversationType.DepartmentChannel:
            case ConversationType.Direct:
                return CanRead(conversation, viewer);   // Okuyabilen yazabilir

            default:
                return false;
        }
    }
}