using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

public class LeaveReadService(AppDbContext context) : ILeaveReadService
{
    public async Task<(IReadOnlyList<LeaveRow> Rows, int TotalCount)> GetUserLeavesPageAsync(
        Guid userId, LeaveListFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<LeaveRequest> query = context.LeaveRequests.Where(l => l.UserId == userId);

        // Yıl: izin o yıl içinde BAŞLAYAN talepler
        if (filter.Year is not null)
        {
            query = query.Where(l => l.StartDate.Year == filter.Year);
        }

        if (filter.Type is not null)
        {
            query = query.Where(l => l.Type == filter.Type);
        }

        if (filter.Status is not null)
        {
            query = query.Where(l => l.Status == filter.Status);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<LeaveRow> rows = await ProjectToRows(query
                .OrderByDescending(l => l.StartDate)
                .ThenByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize))
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task<IReadOnlyList<LeaveRow>> GetLeavesAsync(
        IReadOnlyCollection<LeaveStatus> statuses, DateOnly? from, DateOnly? to, Guid? departmentId, CancellationToken cancellationToken = default)
    {
        // Contains'in SQL'e çevrilebilmesi için dizi: "Status IN ('Approved', 'PendingManager')"
        LeaveStatus[] statusArray = statuses.ToArray();
        IQueryable<LeaveRequest> query = context.LeaveRequests.Where(l => statusArray.Contains(l.Status));

        // İki aralık kesişir: izin, aralık bitmeden başlamış ve aralık başladıktan sonra bitiyorsa
        if (from is not null)
        {
            query = query.Where(l => l.EndDate >= from);
        }

        if (to is not null)
        {
            query = query.Where(l => l.StartDate <= to);
        }

        // Departman: kişinin ŞU ANKİ departmanı
        if (departmentId is not null)
        {
            query = query.Where(l => l.User.DepartmentId == departmentId);
        }

        return await ProjectToRows(query.OrderBy(l => l.StartDate).ThenBy(l => l.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CalendarPersonRow>> GetCalendarPeopleAsync(
        Guid companyId, Guid? departmentId, CancellationToken cancellationToken = default)
    {
        // AppUser'da şirket filtresi yok: CompanyId ELLE. Taslak ve kapalı hesaplar takvimde görünmez.
        IQueryable<AppUser> query = context.Users.Where(u => u.CompanyId == companyId
            && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin));

        if (departmentId is not null)
        {
            query = query.Where(u => u.DepartmentId == departmentId);
        }

        return await query
            .OrderBy(u => u.Department != null ? u.Department.Name : null)
            .ThenBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new CalendarPersonRow(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Title,
                u.ProfilePhotoPath,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null))
            .ToListAsync(cancellationToken);
    }

    // Ortak projeksiyon: talep + sahibinin bilgisi TEK SQL'de (JOIN). Belge yolu dışarı çıkmaz, sadece var mı.
    private static IQueryable<LeaveRow> ProjectToRows(IQueryable<LeaveRequest> query)
    {
        return query.Select(l => new LeaveRow(
            l.Id,
            l.UserId,
            l.User.FirstName,
            l.User.LastName,
            l.User.Title,
            l.User.ProfilePhotoPath,
            l.User.DepartmentId,
            l.User.Department != null ? l.User.Department.Name : null,
            l.Type,
            l.StartDate,
            l.EndDate,
            l.HalfDay,
            l.Days,
            l.Reason,
            l.Status,
            l.DocumentStorageKey != null,
            l.CreatedAt));
    }

    public async Task<IReadOnlySet<Guid>> GetUsersOnLeaveAsync(
    Guid companyId, DateOnly date, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        // Şirket filtresi kapatılır, şirket ELLE verilir (soft delete filtresi çalışmaya devam eder)
        IQueryable<LeaveRequest> query = context.LeaveRequests
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(l => l.CompanyId == companyId
                        && l.Status == LeaveStatus.Approved
                        && l.HalfDay == null
                        && l.StartDate <= date
                        && l.EndDate >= date);

        if (userIds is not null)
        {
            query = query.Where(l => userIds.Contains(l.UserId));
        }

        // Sadece Id'ler gelir; HashSet: "bu kişi izinli mi?" sorusu tek adımda cevaplanır
        List<Guid> ids = await query.Select(l => l.UserId).Distinct().ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

}