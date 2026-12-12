using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Results;
using AutoMapper;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Ham satırlardan ekran sonucunu üreten TEK yer: şifreyi çöz -> eşle -> tepkileri ve dosyaları ekle.
// Sayfa, gönderme, düzenleme ve silme aynı şekli üretir.
public class MessageResultBuilder(
    IMessagingReadService messagingReadService,
    IMessageEncryptor messageEncryptor,
    IChatAttachmentStorage attachmentStorage,
    IMapper mapper)
{
    public async Task<List<MessageResult>> BuildAsync(IReadOnlyList<MessageRow> rows, CancellationToken cancellationToken)
    {
        List<MessageResult> results = rows
            .Select(row => mapper.Map<MessageResult>(messageEncryptor.Decrypt(row)))
            .ToList();

        if (results.Count == 0)
        {
            return results;
        }

        List<Guid> messageIds = results.Select(r => r.Id).ToList();

        // Tepkiler: bütün sayfa için TEK sorgu
        IReadOnlyList<ReactionRow> reactions = await messagingReadService.GetReactionsAsync(messageIds, cancellationToken);
        var reactionsByMessage = reactions.GroupBy(r => r.MessageId).ToDictionary(g => g.Key, g => Summarize(g));

        // Dosyalar: bütün sayfa için TEK sorgu; bağlantılar bellekte imzalanır (S3'e istek yok)
        IReadOnlyList<AttachmentRow> attachments = await messagingReadService.GetAttachmentsAsync(messageIds, cancellationToken);
        var attachmentsByMessage = new Dictionary<Guid, List<AttachmentResult>>();
        foreach (AttachmentRow attachment in attachments)
        {
            if (!attachmentsByMessage.TryGetValue(attachment.MessageId, out List<AttachmentResult>? list))
            {
                list = [];
                attachmentsByMessage[attachment.MessageId] = list;
            }

            list.Add(new AttachmentResult
            {
                Id = attachment.Id,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                SizeInBytes = attachment.SizeInBytes,
                IsImage = ChatFileTypes.IsImage(attachment.ContentType),
                Url = await attachmentStorage.GetDownloadUrlAsync(attachment.StorageKey, attachment.FileName, FileLimits.ChatLinkLifetime)
            });
        }

        foreach (MessageResult result in results)
        {
            if (reactionsByMessage.TryGetValue(result.Id, out IReadOnlyList<ReactionResult>? summary))
            {
                result.Reactions = summary;
            }

            if (attachmentsByMessage.TryGetValue(result.Id, out List<AttachmentResult>? files))
            {
                result.Attachments = files;
            }
        }

        return results;
    }

    public async Task<MessageResult> BuildOneAsync(Guid messageId, CancellationToken cancellationToken)
    {
        MessageRow? row = await messagingReadService.GetMessageAsync(messageId, cancellationToken);
        List<MessageResult> results = await BuildAsync([row!], cancellationToken);
        return results[0];
    }

    // Tek mesajın tepkilerini emojiye göre grupla (ilk verildiği zamana göre sıralı)
    public static IReadOnlyList<ReactionResult> Summarize(IEnumerable<ReactionRow> reactions)
    {
        return reactions
            .GroupBy(r => r.Emoji)
            .OrderBy(g => g.Min(r => r.CreatedAt))
            .Select(g => new ReactionResult
            {
                Emoji = g.Key,
                Count = g.Count(),
                UserIds = g.Select(r => r.UserId).ToList()
            })
            .ToList();
    }
}