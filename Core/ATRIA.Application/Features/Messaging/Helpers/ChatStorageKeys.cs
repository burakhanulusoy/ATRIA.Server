using ATRIA.Application.Constants;

namespace ATRIA.Application.Features.Messaging.Helpers;

// S3 yolları TEK yerde. Geçici yol, kimin hangi sohbete yüklediğini içerir:
// mesaj gönderilirken API bu yolu KENDİSİ kurar, başkasının yüklediği dosya kullanılamaz.
public static class ChatStorageKeys
{
    public static string Pending(Guid companyId, Guid conversationId, Guid userId, Guid uploadId, string contentType)
    {
        return $"chat-pending/{companyId}/{conversationId}/{userId}/{uploadId}{ChatFileTypes.GetExtension(contentType)}";
    }

    public static string Final(Guid companyId, Guid conversationId, Guid attachmentId, string contentType)
    {
        return $"chat/{companyId}/{conversationId}/{attachmentId}{ChatFileTypes.GetExtension(contentType)}";
    }
}