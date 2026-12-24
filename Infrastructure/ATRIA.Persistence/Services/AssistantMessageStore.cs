using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Atria Asistan sohbetleri. ExecuteDelete ve ExecuteUpdate tek SQL cümlesidir: "okunmadıysa" koşulu ve yazma aynı anda olur.
public class AssistantMessageStore(AppDbContext context) : IAssistantMessageStore
{
    public async Task<bool> CanReceiveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users.AnyAsync(u =>
            u.Id == userId
            && u.CompanyId == companyId
            && u.Status == AccountStatus.Active
            && u.Company!.Status != CompanyStatus.Suspended, cancellationToken);
    }

    public async Task AddAndSaveAsync(AssistantMessage message, CancellationToken cancellationToken = default)
    {
        context.AssistantMessages.Add(message);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Yazılamayan mesaj, aynı istekteki sonraki kayıtları da bozmasın
            context.Entry(message).State = EntityState.Detached;
            throw;
        }
    }

    public async Task<List<AssistantMessage>> GetPageAsync(
        Guid userId, long? beforeSequence, int take, CancellationToken cancellationToken = default)
    {
        List<AssistantMessage> messages = await Messages(userId)
            .AsNoTracking()
            .Where(m => beforeSequence == null || m.Sequence < beforeSequence)
            .OrderByDescending(m => m.Sequence)
            .Take(take)
            .ToListAsync(cancellationToken);

        messages.Reverse();
        return messages;
    }

    public async Task<AssistantMessage?> FindAsync(Guid userId, Guid messageId, CancellationToken cancellationToken = default)
    {
        return await Messages(userId).AsNoTracking().FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
    }

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await Messages(userId).CountAsync(m => m.ReadAt == null, cancellationToken);
    }

    public async Task<AssistantMessage?> FindUnreadAsync(
        Guid userId, AssistantMessageKind kind, Guid aboutUserId, CancellationToken cancellationToken = default)
    {
        return await Messages(userId)
            .AsNoTracking()
            .Where(m => m.ReadAt == null && m.Kind == kind && m.AboutUserId == aboutUserId)
            .OrderByDescending(m => m.Sequence)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> UpdateContentIfUnreadAsync(Guid messageId, string content, CancellationToken cancellationToken = default)
    {
        return await Unread(messageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.Content, content), cancellationToken) > 0;
    }

    public async Task<bool> DeleteIfUnreadAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return await Unread(messageId).ExecuteDeleteAsync(cancellationToken) > 0;
    }
    public async Task<List<AssistantMessage>> GetSinceAsync(
    Guid userId, AssistantMessageKind kind, DateTime createdSinceUtc, CancellationToken cancellationToken = default)
    {
        return await Messages(userId)
            .AsNoTracking()
            .Where(m => m.Kind == kind && m.CreatedAt >= createdSinceUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateContentAsync(Guid messageId, string content, CancellationToken cancellationToken = default)
    {
        await AllCompanies()
            .Where(m => m.Id == messageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.Content, content), cancellationToken);
    }

    public async Task<int> MarkReadAsync(Guid userId, long upToSequence, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return await Messages(userId)
            .Where(m => m.ReadAt == null && m.Sequence <= upToSequence)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.ReadAt, (DateTime?)nowUtc), cancellationToken);
    }

    public async Task DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await Messages(userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await AllCompanies().Where(m => m.CreatedAt < createdBeforeUtc).ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<AssistantMessage> Messages(Guid userId)
    {
        return AllCompanies().Where(m => m.UserId == userId);
    }

    private IQueryable<AssistantMessage> Unread(Guid messageId)
    {
        return AllCompanies().Where(m => m.Id == messageId && m.ReadAt == null);
    }

    // Şirket filtresi kapalı: gece işinde, LiveKit bildiriminde ve uygulama sahibinin işleminde şirket token'ı yok.
    // Kişi tek şirkete bağlı olduğu için kişi koşulu yeter; şirket kullanıcısının isteğinde Id token'dan gelir.
    private IQueryable<AssistantMessage> AllCompanies()
    {
        return context.AssistantMessages.IgnoreQueryFilters([QueryFilterNames.Company]);
    }
}