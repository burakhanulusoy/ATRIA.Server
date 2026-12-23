using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Destek talepleri. Şirket tarafında AppDbContext'in şirket filtresi AÇIK kalır; filtre sadece uygulama sahibinin
// kapsamında (SupportScope.ForOwner) kapatılır.
public class SupportTicketStore(AppDbContext context) : ISupportTicketStore
{
    public void Add(SupportTicket ticket)
    {
        context.SupportTickets.Add(ticket);
    }

    public void AddMessage(SupportMessage message)
    {
        context.SupportMessages.Add(message);
    }

    public async Task<SupportTicket?> FindAsync(Guid id, SupportScope scope, CancellationToken cancellationToken = default)
    {
        return await Tickets(scope).FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<(List<SupportTicketRow> Rows, int TotalCount)> GetPageAsync(SupportScope scope, SupportTicketFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<SupportTicket> query = ApplyFilter(Tickets(scope).AsNoTracking(), filter, scope.AllCompanies);

        int totalCount = await query.CountAsync(cancellationToken);

        List<SupportTicketRow> rows = await Sort(query, scope.AllCompanies)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new SupportTicketRow(
                t.Id,
                t.Number,
                t.CreatedAt,
                t.Title,
                t.Topic,
                t.Priority,
                t.Status,
                t.OpenedById,
                t.OpenedByName,
                t.OpenedByRole,
                t.CompanyId,
                context.Companies.Where(c => c.Id == t.CompanyId).Select(c => c.Name).FirstOrDefault(),
                t.LastActivityAt,
                t.WaitingSince,
                t.ResolvedAt,
                t.HasUnreadReply))
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task<IReadOnlyDictionary<SupportTicketStatus, int>> GetStatusCountsAsync(SupportScope scope, CancellationToken cancellationToken = default)
    {
        return await Tickets(scope)
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(r => r.Status, r => r.Count, cancellationToken);
    }

    public async Task<List<SupportMessage>> GetMessagesAsync(Guid ticketId, SupportScope scope, bool includeNotes, CancellationToken cancellationToken = default)
    {
        IQueryable<SupportMessage> query = context.SupportMessages.AsNoTracking();
        if (scope.AllCompanies)
        {
            query = query.IgnoreQueryFilters();
        }

        if (!includeNotes)
        {
            query = query.Where(m => m.Kind != SupportMessageKind.InternalNote);
        }

        return await query
            .Where(m => m.TicketId == ticketId)
            .Include(m => m.Attachments)
            .OrderBy(m => m.SentAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountUrgentWaitingAsync(CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .CountAsync(t => t.Status == SupportTicketStatus.WaitingForAtria && t.Priority == SupportPriority.Urgent, cancellationToken);
    }

    public async Task<DateTime?> GetOldestWaitingSinceAsync(CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .Where(t => t.Status == SupportTicketStatus.WaitingForAtria)
            .MinAsync(t => t.WaitingSince, cancellationToken);
    }

    public async Task<List<SupportTimingRow>> GetTimingsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .Where(t => t.CreatedAt >= sinceUtc)
            .Select(t => new SupportTimingRow(t.CreatedAt, t.FirstRepliedAt, t.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner).CountAsync(t => t.CompanyId == companyId, cancellationToken);
    }

    // ---------- Bildirim ve form (D2) ----------

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOpener(userId)).CountAsync(t => t.HasUnreadReply, cancellationToken);
    }

    public async Task<int> CountGuestTicketsSinceAsync(string email, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .CountAsync(t => t.ContactEmail == email && t.CreatedAt >= sinceUtc, cancellationToken);
    }

    public async Task<SupportMessage?> GetMessageWithTicketAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return await context.SupportMessages
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(m => m.Ticket)
            .FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
    }

    // ---------- Gece işi (D2) ----------
    // ExecuteUpdate ve ExecuteDelete tek SQL cümlesidir: koşul ve yazma aynı anda, araya başka istek giremez.
    // SaveChanges'ten geçmediği için AuditInterceptor'ın "destek mesajı silinemez" kuralına takılmaz.

    public async Task<List<Guid>> GetSilentTicketIdsAsync(DateTime silentBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await SilentTickets(silentBeforeUtc).Select(t => t.Id).ToListAsync(cancellationToken);
    }

    public async Task<bool> ResolveIfSilentAsync(Guid ticketId, DateTime silentBeforeUtc, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        int changed = await SilentTickets(silentBeforeUtc)
            .Where(t => t.Id == ticketId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.Status, SupportTicketStatus.Resolved)
                .SetProperty(t => t.ResolvedAt, (DateTime?)nowUtc)
                .SetProperty(t => t.LastActivityAt, nowUtc)
                .SetProperty(t => t.HasUnreadReply, true), cancellationToken);

        return changed > 0;
    }

    public async Task<int> CloseResolvedAsync(DateTime resolvedBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .Where(t => t.Status == SupportTicketStatus.Resolved && t.ResolvedAt <= resolvedBeforeUtc)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.Status, SupportTicketStatus.Closed), cancellationToken);
    }

    public async Task<List<SupportExpiredRow>> GetExpiredAsync(DateTime resolvedBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await Tickets(SupportScope.ForOwner)
            .Where(t => t.Status == SupportTicketStatus.Closed && t.ResolvedAt <= resolvedBeforeUtc)
            .Select(t => new SupportExpiredRow(t.Id, t.OpenedById == null ? null : t.CompanyId))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<string>> GetStorageKeysAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        return await context.SupportAttachments
            .IgnoreQueryFilters()
            .Where(a => a.Message.TicketId == ticketId)
            .Select(a => a.StorageKey)
            .ToListAsync(cancellationToken);
    }

    // Mesajlar ve dosya kayıtları veritabanındaki CASCADE ile silinir
    public async Task DeleteAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        await Tickets(SupportScope.ForOwner)
            .Where(t => t.Id == ticketId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<SupportTicket> SilentTickets(DateTime silentBeforeUtc)
    {
        return Tickets(SupportScope.ForOwner)
            .Where(t => t.Status == SupportTicketStatus.WaitingForCustomer && t.LastActivityAt <= silentBeforeUtc);
    }

    private IQueryable<SupportTicket> Tickets(SupportScope scope)
    {
        IQueryable<SupportTicket> query = context.SupportTickets;

        if (scope.AllCompanies)
        {
            query = query.IgnoreQueryFilters();
        }

        if (scope.OpenedById is Guid openedById)
        {
            query = query.Where(t => t.OpenedById == openedById);
        }

        return query;
    }

    private static IQueryable<SupportTicket> Sort(IQueryable<SupportTicket> query, bool forOwner)
    {
        if (!forOwner)
        {
            return query.OrderByDescending(t => t.LastActivityAt).ThenByDescending(t => t.Number);
        }

        // Cevap bekleyenler önce: acil olanlar, sonra en uzun bekleyen. Kalanlar son yazışmaya göre.
        return query
            .OrderBy(t => t.Status == SupportTicketStatus.WaitingForAtria ? 0 : 1)
            .ThenBy(t => t.Status == SupportTicketStatus.WaitingForAtria && t.Priority == SupportPriority.Urgent ? 0 : 1)
            .ThenBy(t => t.WaitingSince)
            .ThenByDescending(t => t.LastActivityAt);
    }

    private IQueryable<SupportTicket> ApplyFilter(IQueryable<SupportTicket> query, SupportTicketFilter filter, bool searchCompanies)
    {
        if (filter.Statuses.Count > 0)
        {
            List<SupportTicketStatus> statuses = filter.Statuses.ToList();
            query = query.Where(t => statuses.Contains(t.Status));
        }

        if (filter.Search is not null)
        {
            // Diğer listelerdeki gibi: "%" ve "_" kaçışlı ILIKE
            string escaped = filter.Search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string pattern = $"%{escaped}%";
            long? number = filter.Number;

            query = searchCompanies
                ? query.Where(t => EF.Functions.ILike(t.Title, pattern, "\\")
                    || (number != null && t.Number == number)
                    || context.Companies.Any(c => c.Id == t.CompanyId && EF.Functions.ILike(c.Name, pattern, "\\")))
                : query.Where(t => EF.Functions.ILike(t.Title, pattern, "\\")
                    || (number != null && t.Number == number));
        }

        return query;
    }
}