using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.Persistence.Services;

// Konuşma parçaları. ExecuteUpdate tek SQL cümlesidir: "başkası işlemiyorsa" koşulu ve yazma aynı anda olur.
// Şirket filtresi açık çalışır (istek token'la gelir); sadece saatlik silme bütün şirketlere bakar.
public class MeetingNotePartStore(AppDbContext context) : IMeetingNotePartStore
{
    public async Task<MeetingNotePartClaim> ClaimAsync(MeetingNotePart part, DateTime abandonedBefore, CancellationToken cancellationToken = default)
    {
        MeetingNotePart? existing = await context.MeetingNoteParts
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.MeetingId == part.MeetingId && p.UserId == part.UserId && p.PartId == part.PartId, cancellationToken);

        if (existing is null)
        {
            return await TryAddAsync(part, cancellationToken) ? MeetingNotePartClaim.Claimed : MeetingNotePartClaim.InProgress;
        }

        if (existing.Status == MeetingNotePartStatus.Finished)
        {
            return MeetingNotePartClaim.AlreadyFinished;
        }

        part.Id = existing.Id;
        int claimed = await context.MeetingNoteParts
            .Where(p => p.Id == existing.Id
                && (p.Status == MeetingNotePartStatus.Waiting
                    || (p.Status == MeetingNotePartStatus.Processing && p.AttemptedAt < abandonedBefore)))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Status, MeetingNotePartStatus.Processing)
                .SetProperty(p => p.AttemptedAt, part.AttemptedAt), cancellationToken);

        return claimed > 0 ? MeetingNotePartClaim.Claimed : MeetingNotePartClaim.InProgress;
    }

    public async Task FinishAsync(Guid id, string? encryptedText, bool isUnclear)
    {
        await context.MeetingNoteParts
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Status, MeetingNotePartStatus.Finished)
                .SetProperty(p => p.Text, encryptedText)
                .SetProperty(p => p.IsUnclear, isUnclear));
    }

    public async Task MarkWaitingAsync(Guid id)
    {
        await context.MeetingNoteParts
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Status, MeetingNotePartStatus.Waiting));
    }

    public async Task<decimal> GetSecondsAsync(Guid meetingId, Guid userId, Guid exceptPartId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteParts
            .Where(p => p.MeetingId == meetingId && p.UserId == userId && p.PartId != exceptPartId)
            .SumAsync(p => p.Seconds, cancellationToken);
    }

    public async Task<IReadOnlyList<bool>> GetLastUnclearFlagsAsync(
        Guid meetingId, Guid userId, int take, CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteParts
            .Where(p => p.MeetingId == meetingId && p.UserId == userId && p.Status == MeetingNotePartStatus.Finished)
            .OrderByDescending(p => p.SpokenAt)
            .Take(take)
            .Select(p => p.IsUnclear)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetParticipantNamesAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingParticipants
            .Where(p => p.MeetingId == meetingId && p.Status == MeetingParticipantStatus.Admitted)
            .Select(p => p.User.FirstName + " " + p.User.LastName)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkSpeechLostAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        await context.MeetingNoteSessions
            .Where(s => s.MeetingId == meetingId && !s.HasLostSpeech)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.HasLostSpeech, true), cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingSpeechRow>> GetSpeechAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteParts
            .Where(p => p.MeetingId == meetingId)
            .Join(context.Users, p => p.UserId, u => u.Id, (p, u) => new { Part = p, User = u })
            .OrderBy(x => x.Part.SpokenAt)
            .Select(x => new MeetingSpeechRow(
                x.User.FirstName + " " + x.User.LastName,
                x.Part.SpokenAt,
                x.Part.Seconds,
                x.Part.Text,
                x.Part.IsUnclear,
                x.Part.Status == MeetingNotePartStatus.Finished))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasAnyAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteParts.AnyAsync(p => p.MeetingId == meetingId, cancellationToken);
    }

    public async Task<bool> HasUnfinishedAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingNoteParts
            .AnyAsync(p => p.MeetingId == meetingId && p.Status != MeetingNotePartStatus.Finished, cancellationToken);
    }

    public async Task DeleteForMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        await context.MeetingNoteParts.Where(p => p.MeetingId == meetingId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        IQueryable<Guid> expiredMeetingIds = context.MeetingNoteParts
            .Where(p => p.CreatedAt < createdBeforeUtc)
            .Select(p => p.MeetingId);

        return await context.MeetingNoteParts
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(p => expiredMeetingIds.Contains(p.MeetingId))
            .ExecuteDeleteAsync(cancellationToken);
    }

    // Aynı parça aynı anda iki kez geldiyse benzersiz indeks ikincisini durdurur: false
    private async Task<bool> TryAddAsync(MeetingNotePart part, CancellationToken cancellationToken)
    {
        context.MeetingNoteParts.Add(part);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.Entry(part).State = EntityState.Detached;
            return false;
        }
    }
}