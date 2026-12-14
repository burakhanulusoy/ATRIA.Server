using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// WorkTask CompanyEntity: şirket ve soft delete filtreleri otomatik (GetToDoTasksDueBetweenAsync hariç, açıklaması orada)
// Bütün sorgular sadece Görevlerim'de görünen görevleri okur: kişisel görevler + toplantı bittiğinde kişiye düşmüş
// toplantı görevleri (InMyTasks). Toplantı sürerken verilen görevler sadece toplantının görev listesindedir.
public class WorkTaskReadService(AppDbContext context) : IWorkTaskReadService
{

    // Görevlerim'de görünen görevler
    private static IQueryable<WorkTask> InMyTasks(IQueryable<WorkTask> query)
    {
        return query.Where(t => t.Kind == WorkTaskKind.Personal || t.ReleasedAt != null);
    }

    public async Task<(IReadOnlyList<WorkTask> Tasks, int TotalCount)> GetUserTasksPageAsync(
        Guid userId, WorkTaskFilter? filter, DateOnly today, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<WorkTask> query = InMyTasks(context.WorkTasks.AsNoTracking()).Where(t => t.AssigneeId == userId);

        switch (filter)
        {
            case WorkTaskFilter.ToDo:
                query = query.Where(t => t.Status == WorkTaskStatus.ToDo && t.DueDate >= today);
                break;
            case WorkTaskFilter.Overdue:
                query = query.Where(t => t.Status == WorkTaskStatus.ToDo && t.DueDate < today);
                break;
            case WorkTaskFilter.AwaitingApproval:
                query = query.Where(t => t.Status == WorkTaskStatus.AwaitingApproval);
                break;
            case WorkTaskFilter.Done:
                query = query.Where(t => t.Status == WorkTaskStatus.Done);
                break;
        }

        int totalCount = await query.CountAsync(cancellationToken);

        // Sıra: Yapıldı filtresinde en yeni bitiş üstte (geçmişe bakılıyor).
        // Diğerlerinde açık görevler önce, en yakın bitiş üstte ("ne yapmam lazım?"); Hepsi'nde yapılanlar en altta.
        IOrderedQueryable<WorkTask> ordered;
        if (filter == WorkTaskFilter.Done)
        {
            ordered = query.OrderByDescending(t => t.DueDate).ThenByDescending(t => t.CompletedAt);
        }
        else
        {
            ordered = query.OrderBy(t => t.Status == WorkTaskStatus.Done).ThenBy(t => t.DueDate).ThenBy(t => t.CreatedAt);
        }

        List<WorkTask> tasks = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (tasks, totalCount);
    }

    public async Task<IReadOnlyList<WorkTask>> GetUserTasksDueBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        return await InMyTasks(context.WorkTasks.AsNoTracking())
            .Where(t => t.AssigneeId == userId && t.DueDate >= from && t.DueDate <= to)
            .OrderBy(t => t.DueDate)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkTaskCounts> GetUserTaskCountsAsync(Guid userId, DateOnly today, CancellationToken cancellationToken = default)
    {
        // Tek sorgu: durum + "gecikmiş mi" ikilisine göre gruplayıp say
        // (SQL: GROUP BY "Status", ("Status" = 'ToDo' AND "DueDate" < @today))
        var groups = await InMyTasks(context.WorkTasks)
            .Where(t => t.AssigneeId == userId)
            .GroupBy(t => new { t.Status, IsOverdue = t.Status == WorkTaskStatus.ToDo && t.DueDate < today })
            .Select(g => new { g.Key.Status, g.Key.IsOverdue, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int toDo = groups.Where(g => g.Status == WorkTaskStatus.ToDo && !g.IsOverdue).Sum(g => g.Count);
        int overdue = groups.Where(g => g.IsOverdue).Sum(g => g.Count);
        int awaiting = groups.Where(g => g.Status == WorkTaskStatus.AwaitingApproval).Sum(g => g.Count);
        int done = groups.Where(g => g.Status == WorkTaskStatus.Done).Sum(g => g.Count);

        return new WorkTaskCounts(toDo, awaiting, overdue, done);
    }

    public async Task<IReadOnlyList<WorkTask>> GetToDoTasksDueBetweenAsync(
        Guid companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        // Hangfire işinde token yok: şirket filtresi kapatılır, şirket ELLE verilir (soft delete filtresi çalışır)
        return await InMyTasks(context.WorkTasks.AsNoTracking()
                   .IgnoreQueryFilters([QueryFilterNames.Company]))
              .Where(t => t.CompanyId == companyId
                        && t.Status == WorkTaskStatus.ToDo
                        && t.DueDate >= from
                        && t.DueDate <= to)
            .OrderBy(t => t.AssigneeId)
            .ThenBy(t => t.DueDate)
            .ToListAsync(cancellationToken);
    }
}