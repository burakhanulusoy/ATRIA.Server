using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// ExecuteDelete doğrudan DELETE gönderir: soft delete'e çevrilmez, satırlar gerçekten gider.
// Şirket filtresi kapalı: işler token'sız çalışır; koşul ya toplantının Id'si ya da saklama süresidir.
public class MeetingNoteStore(AppDbContext context) : IMeetingNoteStore
{
    public async Task<IReadOnlyList<LiveMeetingRef>> GetActiveMeetingsAsync(CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteSessions
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(s => s.IsActive)
            .Select(s => new LiveMeetingRef(s.MeetingId, s.CompanyId, s.StartedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteDeclinedAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        await Consents()
            .Where(c => c.MeetingId == meetingId && c.Decision == MeetingNoteDecision.Declined)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteDeclinedBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await Consents()
            .Where(c => c.Decision == MeetingNoteDecision.Declined && c.CreatedAt < createdBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteConsentsBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await Consents()
            .Where(c => c.CreatedAt < createdBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
    public async Task FailUnfinishedSummariesBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        await context.MeetingSummaries
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(s => s.Status == MeetingSummaryStatus.Preparing && s.CreatedAt < createdBeforeUtc)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Status, MeetingSummaryStatus.Failed), cancellationToken);
    }

    private IQueryable<MeetingNoteConsent> Consents()
    {
        return context.MeetingNoteConsents.IgnoreQueryFilters([QueryFilterNames.Company]);
    }
}