using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.Persistence.Services;

public class NotificationStore(AppDbContext context) : INotificationStore
{
    public async Task<bool> AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        context.Notifications.Add(notification);

        try
        {
            await SaveAsync(notification, cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public async Task<Notification?> FindGroupAsync(Guid userId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        return await context.Notifications
            .FirstOrDefaultAsync(n => n.UserId == userId && n.Kind == kind && n.ItemCount != null, cancellationToken);
    }

    public async Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Yazılamayan bildirim, aynı istekteki sonraki kayıtları da bozmasın
            context.Entry(notification).State = EntityState.Detached;
            throw;
        }
    }

    public async Task<List<Guid>> GetOpenGroupUserIdsAsync(Guid companyId, NotificationKind kind, CancellationToken cancellationToken = default)
    {
        return await context.Notifications
            .Where(n => n.CompanyId == companyId && n.Kind == kind && n.ItemCount > 0)
            .Select(n => n.UserId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Notification>> GetPageAsync(
        Guid userId, bool unreadOnly, Guid? beforeId, int take, CancellationToken cancellationToken = default)
    {
        IQueryable<Notification> query = OwnedBy(userId).AsNoTracking();

        if (unreadOnly)
        {
            query = query.Where(n => n.ReadAt == null);
        }

        if (beforeId is not null)
        {
            DateTime? before = await OwnedBy(userId)
                .Where(n => n.Id == beforeId)
                .Select(n => (DateTime?)n.SentAt)
                .FirstOrDefaultAsync(cancellationToken);

            // O bildirim artık yoksa karşılaştırma hiçbir satırda sağlanmaz, liste boş döner
            query = query.Where(n => n.SentAt < before);
        }

        return await query
            .OrderByDescending(n => n.SentAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await OwnedBy(userId).CountAsync(n => n.ReadAt == null, cancellationToken);
    }

    public async Task<int> CountNewAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await OwnedBy(userId).CountAsync(n =>
            n.ReadAt == null
            && !context.Users.Any(u => u.Id == userId && u.NotificationsSeenAt >= n.SentAt), cancellationToken);
    }

    // ExecuteUpdate tek SQL cümlesidir: kullanıcının diğer alanlarına dokunmaz
    public async Task MarkSeenAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        await context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.NotificationsSeenAt, (DateTime?)nowUtc), cancellationToken);
    }

    public async Task<bool> MarkReadAsync(Guid userId, Guid notificationId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        // Zaten okunduysa ilk okunma zamanı kalır
        return await OwnedBy(userId)
            .Where(n => n.Id == notificationId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.ReadAt, n => (DateTime?)(n.ReadAt ?? nowUtc)), cancellationToken) > 0;
    }

    public async Task MarkAllReadAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        await OwnedBy(userId)
            .Where(n => n.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.ReadAt, (DateTime?)nowUtc), cancellationToken);
    }

    public async Task<int> DeleteOlderThanAsync(DateTime sentBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await context.Notifications.Where(n => n.SentAt < sentBeforeUtc).ExecuteDeleteAsync(cancellationToken);
    }


    private IQueryable<Notification> OwnedBy(Guid userId)
    {
        return context.Notifications.Where(n => n.UserId == userId);
    }
}