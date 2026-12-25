using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// ExecuteDelete doğrudan SQL'dir, SaveChanges'ten geçmez: satırlar soft delete'e çevrilmez, gerçekten silinir.
public class MessageRetentionStore(AppDbContext context) : IMessageRetentionStore
{
    public async Task<MessageRetentionCounts> CountAsync(Guid companyId, DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        int messages = await Expired(companyId, createdBeforeUtc).CountAsync(cancellationToken);
        int files = await context.MessageAttachments
            .IgnoreQueryFilters()
            .CountAsync(a => a.CompanyId == companyId && a.Message.CreatedAt < createdBeforeUtc, cancellationToken);

        return new MessageRetentionCounts(messages, files);
    }

    public async Task<ExpiredMessageBatch> GetBatchAsync(Guid companyId, DateTime createdBeforeUtc, int size, CancellationToken cancellationToken = default)
    {
        List<Guid> messageIds = await Expired(companyId, createdBeforeUtc)
            .OrderBy(m => m.CreatedAt)
            .Take(size)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        List<string> storageKeys = await context.MessageAttachments
            .IgnoreQueryFilters()
            .Where(a => messageIds.Contains(a.MessageId))
            .Select(a => a.StorageKey)
            .ToListAsync(cancellationToken);

        return new ExpiredMessageBatch(messageIds, storageKeys);
    }

    public async Task DeleteAsync(IReadOnlyList<Guid> messageIds, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.MessageReactions.IgnoreQueryFilters()
            .Where(r => messageIds.Contains(r.MessageId))
            .ExecuteDeleteAsync(cancellationToken);
        await context.MessageAttachments.IgnoreQueryFilters()
            .Where(a => messageIds.Contains(a.MessageId))
            .ExecuteDeleteAsync(cancellationToken);
        await context.Messages.IgnoreQueryFilters()
            .Where(m => m.ReplyToMessageId != null && messageIds.Contains(m.ReplyToMessageId.Value))
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.ReplyToMessageId, (Guid?)null), cancellationToken);
        await context.Messages.IgnoreQueryFilters()
            .Where(m => messageIds.Contains(m.Id))
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<Message> Expired(Guid companyId, DateTime createdBeforeUtc)
    {
        return context.Messages
            .IgnoreQueryFilters()
            .Where(m => m.CompanyId == companyId && m.CreatedAt < createdBeforeUtc);
    }
}