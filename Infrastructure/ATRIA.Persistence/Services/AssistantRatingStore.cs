using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.Persistence.Services;

public class AssistantRatingStore(AppDbContext context) : IAssistantRatingStore
{
    public async Task<IReadOnlyDictionary<Guid, AssistantRating>> GetAsync(
        IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default)
    {
        return await context.AssistantAnswerRatings
            .Where(r => messageIds.Contains(r.MessageId))
            .ToDictionaryAsync(r => r.MessageId, r => r.Rating, cancellationToken);
    }

    public async Task SaveAsync(Guid companyId, Guid messageId, AssistantRating rating, CancellationToken cancellationToken = default)
    {
        if (await ChangeAsync(messageId, rating, cancellationToken))
        {
            return;
        }

        var row = new AssistantAnswerRating { CompanyId = companyId, MessageId = messageId, Rating = rating };
        context.AssistantAnswerRatings.Add(row);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Çift tıklama: satırı diğer istek açtı
            context.Entry(row).State = EntityState.Detached;
            await ChangeAsync(messageId, rating, cancellationToken);
        }
    }

    public async Task<(int Liked, int Disliked)> CountAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        Dictionary<AssistantRating, int> counts = await context.AssistantAnswerRatings
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc)
            .GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Rating, g => g.Count, cancellationToken);

        return (counts.GetValueOrDefault(AssistantRating.Liked), counts.GetValueOrDefault(AssistantRating.Disliked));
    }

    private async Task<bool> ChangeAsync(Guid messageId, AssistantRating rating, CancellationToken cancellationToken)
    {
        return await context.AssistantAnswerRatings
            .Where(r => r.MessageId == messageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Rating, rating), cancellationToken) > 0;
    }
}