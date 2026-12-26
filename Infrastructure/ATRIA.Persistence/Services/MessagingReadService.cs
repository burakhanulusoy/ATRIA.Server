using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ATRIA.Persistence.Services;

public class MessagingReadService(AppDbContext context) : IMessagingReadService
{
    // Mesaj -> satır dönüşümü. Expression olarak tutulur: EF bunu SQL'e çevirir (sadece gereken sütunlar gelir).
    // Hem sayfa sorgusu hem tek mesaj sorgusu aynı dönüşümü kullanır; satırın şekli tek yerde tanımlı.
    private static readonly Expression<Func<Message, MessageRow>> ToRow = m => new MessageRow(
        m.Id,
        m.ConversationId,
        m.Sequence,
        m.Kind,
        m.Sender == null
            ? null
            : new MessageSenderRow(m.Sender.Id, m.Sender.FirstName, m.Sender.LastName, m.Sender.Title, m.Sender.ProfilePhotoPath),
        m.Content,
        m.IsEncrypted,
        m.CreatedAt,
        m.EditedAt,
        m.RemovedAt != null,
        m.PinnedAt != null,
        m.ReplyToMessage == null
            ? null
            : new ReplyPreviewRow(
                m.ReplyToMessage.Id,
                m.ReplyToMessage.Sender != null ? m.ReplyToMessage.Sender.FirstName : null,
                m.ReplyToMessage.Content,
                m.ReplyToMessage.IsEncrypted,
                                m.ReplyToMessage.RemovedAt != null),
        m.Call == null
            ? null
            : new MessageCallRow(m.Call.CallerId, m.Call.Outcome!.Value, m.Call.DurationSeconds));


    // Sorgu mesajlardan değil SOHBETLERDEN başlar: her sohbet için (ConversationId, Sequence) indeksinin sadece sonuna bakılır.
    // Mesajlardan başlayıp gruplamak (GroupBy) o sohbetlerin bütün mesajlarını okur (yük testinde 1-2 saniye, 26 Aralık 2026).
    public async Task<IReadOnlyDictionary<Guid, long>> GetLatestSequencesAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
    {
        // SQL: SELECT c."Id", (SELECT MAX("Sequence") FROM "Messages" WHERE "ConversationId" = c."Id") FROM "Conversations" c
        var rows = await context.Conversations
            .Where(c => conversationIds.Contains(c.Id))
            .Select(c => new { ConversationId = c.Id, MaxSequence = c.Messages.Max(m => (long?)m.Sequence) })
            .ToListAsync(cancellationToken);

        // Hiç mesajı olmayan sohbet sonuçta yer almaz
        return rows
            .Where(r => r.MaxSequence is not null)
            .ToDictionary(r => r.ConversationId, r => r.MaxSequence!.Value);
    }

    public async Task<IReadOnlyList<LastMessageRow>> GetLastMessagesAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
    {
        // 1) Her sohbetin son mesajının Id'si. Sadece Id seçilir: birden çok alan seçilirse EF bunu bütün mesajları
        //    numaralayan bir sorguya (ROW_NUMBER) çevirir ve hız kaybolur.
        List<Guid?> lastMessageIds = await context.Conversations
            .Where(c => conversationIds.Contains(c.Id))
            .Select(c => c.Messages
                .OrderByDescending(m => m.Sequence)
                .Select(m => (Guid?)m.Id)
                .FirstOrDefault())
            .ToListAsync(cancellationToken);

        List<Guid> messageIds = lastMessageIds.OfType<Guid>().ToList();   // Mesajı olmayan sohbet boş gelir
        if (messageIds.Count == 0)
        {
            return [];
        }

        // 2) Sadece o mesajların içeriği (sohbet başına bir satır)
        return await context.Messages
            .Where(m => messageIds.Contains(m.Id))
            .Select(m => new LastMessageRow(
                m.ConversationId,
                m.Sequence,
                m.Sender != null ? m.Sender.FirstName : null,
                m.Content,
                m.IsEncrypted,
                m.RemovedAt != null,
                m.Kind,
                m.CreatedAt,
                m.Call == null
                    ? null
                    : new MessageCallRow(m.Call.CallerId, m.Call.Outcome!.Value, m.Call.DurationSeconds)))
            .ToListAsync(cancellationToken);
    }


    public async Task<IReadOnlyDictionary<Guid, int>> GetUnreadCountsAsync(Guid userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
    {
        // Mesajları kişinin üyelik satırıyla birleştir (join): her sohbetin kendi "son okuduğum" sınırı var.
        // Sayılmayanlar: kendi mesajları, silinmiş mesajlar, temizlediği noktadan öncekiler.
        // Asistan mesajının göndereni yok (null): "SenderId == null ||" olmadan SQL'de null karşılaştırması onları dışarıda bırakırdı.
        // Arama notu sadece CEVAPSIZSA sayılır (açılan ya da reddedilen aramayı kişi zaten gördü). Notun göndereni arayan:
        // arayanın kendi notu zaten sayılmaz, cevapsız arama sadece arananda okunmamış görünür (14 Aralık 2026 kararı).
        var query =
            from message in context.Messages
            join member in context.ConversationMembers on message.ConversationId equals member.ConversationId
            where member.UserId == userId
                  && conversationIds.Contains(message.ConversationId)
                  && message.Sequence > member.LastReadSequence
                  && message.Sequence > member.ClearedBeforeSequence
                  && (message.SenderId == null || message.SenderId != userId)
                  && message.RemovedAt == null
                  && (message.Kind != MessageKind.Call || message.Call!.Outcome == CallOutcome.Missed)
            group message by message.ConversationId into g
            select new { ConversationId = g.Key, Count = g.Count() };

        Dictionary<Guid, int> counts = await query.ToDictionaryAsync(x => x.ConversationId, x => x.Count, cancellationToken);
        return counts;
    }

    public async Task<IReadOnlyList<MessageRow>> GetMessagesAsync(Guid conversationId, long clearedBeforeSequence, long? beforeSequence, int take, CancellationToken cancellationToken = default)
    {
        IQueryable<Message> query = context.Messages
            .Where(m => m.ConversationId == conversationId && m.Sequence > clearedBeforeSequence);

        if (beforeSequence.HasValue)
        {
            query = query.Where(m => m.Sequence < beforeSequence.Value);
        }

        // En yeniden geriye doğru al (sayfa = son N mesaj), sonra ekranda eskiden yeniye dursun diye çevir
        List<MessageRow> rows = await query
            .OrderByDescending(m => m.Sequence)
            .Take(take)
            .Select(ToRow)
            .ToListAsync(cancellationToken);

        rows.Reverse();
        return rows;
    }

    public async Task<MessageRow?> GetMessageAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return await context.Messages
            .Where(m => m.Id == messageId)
            .Select(ToRow)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> CountSeenAsync(Guid conversationId, long sequence, Guid? excludeUserId, CancellationToken cancellationToken = default)
    {
        // SQL'de tek COUNT: üyelik satırlarından "son okuduğu >= bu mesaj" olanlar
        return await context.ConversationMembers
            .Where(m => m.ConversationId == conversationId
                        && m.LastReadSequence >= sequence
                        && (excludeUserId == null || m.UserId != excludeUserId))
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReactionRow>> GetReactionsAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default)
    {
        // Soft delete filtresi otomatik: geri alınan tepkiler gelmez
        return await context.MessageReactions
            .Where(r => messageIds.Contains(r.MessageId))
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReactionRow(r.MessageId, r.Emoji, r.UserId, r.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttachmentRow>> GetAttachmentsAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default)
    {
        return await context.MessageAttachments
            .Where(a => messageIds.Contains(a.MessageId))
            .OrderBy(a => a.CreatedAt)
            .Select(a => new AttachmentRow(a.Id, a.MessageId, a.FileName, a.ContentType, a.SizeInBytes, a.StorageKey))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SharedFileRow>> GetSharedFilesAsync(Guid conversationId, long clearedBefore, long? beforeSequence, int take, CancellationToken cancellationToken = default)
    {
        // Silinmiş mesajların dosyaları zaten silindi (soft delete filtresi onları dışarıda bırakır)
        IQueryable<MessageAttachment> query = context.MessageAttachments
            .Where(a => a.Message.ConversationId == conversationId && a.Message.Sequence > clearedBefore);

        if (beforeSequence.HasValue)
        {
            query = query.Where(a => a.Message.Sequence < beforeSequence.Value);
        }

        return await query
            .OrderByDescending(a => a.Message.Sequence)
            .ThenBy(a => a.CreatedAt)
            .Take(take)
            .Select(a => new SharedFileRow(a.Id, a.MessageId, a.Message.Sequence, a.FileName, a.ContentType, a.SizeInBytes, a.StorageKey, a.CreatedAt))
            .ToListAsync(cancellationToken);
    }

}