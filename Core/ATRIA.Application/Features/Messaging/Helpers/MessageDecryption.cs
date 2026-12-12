using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Okuma servisinden gelen satırlardaki şifreli metinleri çözer.
// "with": record'un kopyasını, sadece belirtilen alan değişmiş olarak oluşturur (asıl satır değişmez).
public static class MessageDecryption
{
    public static MessageRow Decrypt(this IMessageEncryptor encryptor, MessageRow row)
    {
        string content = DecryptIfNeeded(encryptor, row.Content, row.IsEncrypted, row.IsRemoved, row.ConversationId);

        // Alıntılanan mesaj aynı sohbette: aynı sohbet Id'siyle çözülür
        ReplyPreviewRow? reply = row.ReplyTo;
        if (reply is not null)
        {
            reply = reply with { Content = DecryptIfNeeded(encryptor, reply.Content, reply.IsEncrypted, reply.IsRemoved, row.ConversationId) };
        }

        return row with { Content = content, ReplyTo = reply };
    }

    public static LastMessageRow Decrypt(this IMessageEncryptor encryptor, LastMessageRow row)
    {
        return row with { Content = DecryptIfNeeded(encryptor, row.Content, row.IsEncrypted, row.IsRemoved, row.ConversationId) };
    }

    // Şifreli değilse, silinmişse (metni boşaltılmış) ya da boşsa olduğu gibi döner
    private static string DecryptIfNeeded(IMessageEncryptor encryptor, string content, bool isEncrypted, bool isRemoved, Guid conversationId)
    {
        if (!isEncrypted || isRemoved || string.IsNullOrEmpty(content))
        {
            return content;
        }

        return encryptor.Decrypt(content, conversationId);
    }
}