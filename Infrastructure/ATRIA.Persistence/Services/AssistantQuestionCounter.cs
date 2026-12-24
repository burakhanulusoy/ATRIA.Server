using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.Persistence.Services;

// Günlük soru sayacı. ExecuteUpdate tek SQL cümlesidir: "sınırın altındaysa" koşulu ve artırma aynı anda olur.
public class AssistantQuestionCounter(AppDbContext context) : IAssistantQuestionCounter
{
    public async Task<int> GetAsync(Guid userId, DateOnly day, CancellationToken cancellationToken = default)
    {
        return await Rows(userId, day).Select(u => u.QuestionCount).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryIncrementAsync(
        Guid companyId, Guid userId, DateOnly day, int limit, CancellationToken cancellationToken = default)
    {
        if (await IncrementAsync(userId, day, limit, cancellationToken))
        {
            return true;
        }

        if (await Rows(userId, day).AnyAsync(cancellationToken))
        {
            return false;   // Satır var ama artmadı: sınır dolu
        }

        // Günün ilk sorusu
        var row = new AssistantDailyUsage { CompanyId = companyId, UserId = userId, Day = day, QuestionCount = 1 };
        context.AssistantDailyUsages.Add(row);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Aynı anda gelen başka bir soru satırı açtı
            context.Entry(row).State = EntityState.Detached;
            return await IncrementAsync(userId, day, limit, cancellationToken);
        }
    }

    public async Task DecrementAsync(Guid userId, DateOnly day)
    {
        await Rows(userId, day)
            .Where(u => u.QuestionCount > 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.QuestionCount, u => u.QuestionCount - 1));
    }

    public async Task<int> DeleteBeforeAsync(DateOnly day, CancellationToken cancellationToken = default)
    {
        // Gece işinde şirket token'ı yok
        return await context.AssistantDailyUsages
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(u => u.Day < day)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<bool> IncrementAsync(Guid userId, DateOnly day, int limit, CancellationToken cancellationToken)
    {
        return await Rows(userId, day)
            .Where(u => u.QuestionCount < limit)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.QuestionCount, u => u.QuestionCount + 1), cancellationToken) > 0;
    }

    private IQueryable<AssistantDailyUsage> Rows(Guid userId, DateOnly day)
    {
        return context.AssistantDailyUsages.Where(u => u.UserId == userId && u.Day == day);
    }
}