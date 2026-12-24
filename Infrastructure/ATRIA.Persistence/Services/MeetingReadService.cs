using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

// Meeting ve MeetingParticipant CompanyEntity: şirket ve soft delete filtreleri otomatik
// (GetMeetingCompanyIdAsync hariç, açıklaması orada).
public class MeetingReadService(AppDbContext context) : IMeetingReadService
{
    public async Task<Guid?> GetMeetingCompanyIdAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        // Webhook token'sız gelir: şirket filtresi kapatılır. Sadece şirket Id'si okunur, başka veri değil.
        return await context.Meetings
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(m => m.Id == meetingId)
            .Select(m => (Guid?)m.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LiveMeetingRow>> GetVisibleLiveMeetingsAsync(
        Guid userId, Guid? departmentId, bool isManager, CancellationToken cancellationToken = default)
    {
        return await context.Meetings
            .Where(m => m.Status == MeetingStatus.Live)
            // Görünürlük (MeetingPolicy.CanSee ile aynı kural, SQL'de)
            .Where(m =>
                m.Type == MeetingType.Company
                || (m.Type == MeetingType.Department && (isManager || m.DepartmentId == departmentId))
                || m.Participants.Any(p => p.UserId == userId
                    && (p.Status == MeetingParticipantStatus.Invited
                        || p.Status == MeetingParticipantStatus.Admitted
                        || (p.Status == MeetingParticipantStatus.Requested && m.Type != MeetingType.Secret))))
            .OrderByDescending(m => m.StartedAt)
            .Select(m => new LiveMeetingRow(
                m.Id,
                m.Title,
                m.Type,
                m.Department != null ? m.Department.Name : null,
                m.OwnerId,
                m.Owner.FirstName,
                m.Owner.LastName,
                m.StartedAt,
                m.Capacity,
                m.Participants.Count(p => p.IsConnected),
                                m.Participants.Where(p => p.UserId == userId).Select(p => (MeetingParticipantStatus?)p.Status).FirstOrDefault(),
                // Boş oda: son ayrılış anı; hiç kimse bağlanmadıysa başlangıç anı
                m.Participants.Any(p => p.IsConnected)
                    ? (DateTime?)null
                    : (m.Participants.Max(p => p.LastLeftAt) ?? m.StartedAt)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingParticipantRow>> GetParticipantsAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingParticipants
            .Where(p => p.MeetingId == meetingId)
            .OrderBy(p => p.User.FirstName)
            .ThenBy(p => p.User.LastName)
            .Select(p => new MeetingParticipantRow(
                p.UserId,
                p.User.FirstName,
                p.User.LastName,
                p.User.Title,
                p.User.ProfilePhotoPath,
                p.Status,
                p.IsConnected))
            .ToListAsync(cancellationToken);
    }


    public async Task<IReadOnlyList<MeetingMessageRow>> GetMessagesAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingMessages
            .Where(m => m.MeetingId == meetingId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new MeetingMessageRow(
                m.Id,
                m.SenderId,
                m.Sender.FirstName,
                m.Sender.LastName,
                m.Content,
                m.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> GetUsersInMeetingAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        // Şirket filtresi kapatılır, şirket ELLE verilir (soft delete filtresi çalışmaya devam eder)
        IQueryable<MeetingParticipant> query = context.MeetingParticipants
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(p => p.CompanyId == companyId && p.IsConnected && p.Meeting.Status == MeetingStatus.Live);

        if (userIds is not null)
        {
            query = query.Where(p => userIds.Contains(p.UserId));
        }

        List<Guid> ids = await query.Select(p => p.UserId).Distinct().ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public async Task<IReadOnlyList<LiveMeetingRef>> GetAllLiveMeetingsAsync(CancellationToken cancellationToken = default)
    {
        // Şirket filtresi kapalı: temizlik işi token'sız ve bütün şirketler için çalışır (soft delete filtresi çalışır)
        return await context.Meetings
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(m => m.Status == MeetingStatus.Live)
            .Select(m => new LiveMeetingRef(m.Id, m.CompanyId, m.StartedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingTaskRow>> GetMeetingTasksAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.WorkTasks
            .Where(t => t.MeetingId == meetingId
                        && (t.MeetingState == MeetingTaskState.Pending
                            || t.MeetingState == MeetingTaskState.Accepted
                            || t.MeetingState == MeetingTaskState.Rejected))
            .OrderBy(t => t.CreatedAt)
            .Select(t => new MeetingTaskRow(
                t.Id,
                t.AssigneeId,
                t.Assignee.FirstName,
                t.Assignee.LastName,
                t.Title,
                t.Note,
                t.DueDate,
                t.MeetingState!.Value,
                t.RejectionReason,
                t.CancelRequestReason))
            .ToListAsync(cancellationToken);
    }


    // =====================================================================
    // GEÇMİŞ VE TUTANAK (sadece biten toplantılar)
    // =====================================================================

    public async Task<(IReadOnlyList<MeetingHistoryRow> Rows, int TotalCount)> GetHistoryPageAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<Meeting> query = VisibleEndedMeetings(scope, filter);

        int totalCount = await query.CountAsync(cancellationToken);

        List<MeetingHistoryRow> rows = await ToHistoryRows(query
                .OrderByDescending(m => m.StartedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize))
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task<IReadOnlyList<MeetingHistoryRow>> GetHistoryAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, CancellationToken cancellationToken = default)
    {
        return await ToHistoryRows(VisibleEndedMeetings(scope, filter).OrderByDescending(m => m.StartedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingTaskExportRow>> GetHistoryTasksAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, CancellationToken cancellationToken = default)
    {
        // Görünen toplantıların Id'leri alt sorgu olarak kalır (tek SQL: ... WHERE "MeetingId" IN (SELECT ...))
        IQueryable<Guid?> meetingIds = VisibleEndedMeetings(scope, filter).Select(m => (Guid?)m.Id);

        return await context.WorkTasks
            .Where(t => t.ReleasedAt != null && meetingIds.Contains(t.MeetingId))
            .OrderByDescending(t => t.Meeting!.StartedAt)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new MeetingTaskExportRow(
                t.Meeting!.StartedAt,
                t.Meeting.Title,
                t.Title,
                t.Assignee.FirstName,
                t.Assignee.LastName,
                t.Assignee.Department != null ? t.Assignee.Department.Name : null,
                t.DueDate,
                t.Status,
                t.CompletedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingMinutesParticipantRow>> GetMinutesParticipantsAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.MeetingParticipants
            .Where(p => p.MeetingId == meetingId)
            .OrderBy(p => p.FirstJoinedAt == null)          // Hiç girmeyenler sonda
            .ThenBy(p => p.FirstJoinedAt)
            .ThenBy(p => p.User.FirstName)
            .ThenBy(p => p.User.LastName)
            .Select(p => new MeetingMinutesParticipantRow(
                p.UserId,
                p.User.FirstName,
                p.User.LastName,
                p.User.Title,
                p.Status,
                p.InvitedById,
                p.FirstJoinedAt,
                p.ConnectedSeconds))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingMinutesTaskRow>> GetMinutesTasksAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        return await context.WorkTasks
            .Where(t => t.MeetingId == meetingId)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new MeetingMinutesTaskRow(
                t.Id,
                t.Title,
                t.Note,
                t.AssigneeId,
                t.Assignee.FirstName,
                t.Assignee.LastName,
                t.DueDate,
                t.MeetingState!.Value,
                t.Status,
                t.ReleasedAt,
                t.CompletedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkTaskHistoryRow>> GetTaskHistoriesAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
    {
        if (taskIds.Count == 0)
        {
            return [];
        }

        return await context.WorkTaskHistories
            .Where(h => taskIds.Contains(h.WorkTaskId))
            .OrderBy(h => h.CreatedAt)
            .Select(h => new WorkTaskHistoryRow(h.WorkTaskId, h.Action, h.ActorId, h.ActorName, h.Note, h.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    // =====================================================================
    // TOPLANTI HAFIZASI
    // =====================================================================

    public async Task<IReadOnlyList<MeetingMemoryRow>> GetVisibleMemoriesAsync(
    MeetingHistoryScope scope, string model, CancellationToken cancellationToken = default)
    {
        return await MeetingsWithVisibleSummary(scope, DateTime.UnixEpoch, DateTime.UtcNow)
            .Join(
                context.MeetingMemories.Where(memory => memory.Model == model),
                m => m.Id,
                memory => memory.MeetingId,
                (m, memory) => new MeetingMemoryRow(m.Id, m.StartedAt, memory.Vectors))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetVisibleSummaryIdsAsync(
        MeetingHistoryScope scope, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        return await WithReadySummary(MeetingsWithVisibleSummary(scope, fromUtc, toUtc))
            .OrderByDescending(m => m.StartedAt)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid?> FindLastAttendedSummaryIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        IQueryable<Meeting> attended = context.Meetings
            .Where(m => m.Status == MeetingStatus.Ended
                && m.Type != MeetingType.Secret
                && m.Participants.Any(p => p.UserId == userId && p.FirstJoinedAt != null));

        return await WithReadySummary(attended)
            .OrderByDescending(m => m.StartedAt)
            .Select(m => (Guid?)m.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Kişinin özetini görebildiği toplantılar: geçmişte gördükleri + özeti onunla paylaşılanlar. Gizli toplantı müdüre de gelmez.
    private IQueryable<Meeting> MeetingsWithVisibleSummary(MeetingHistoryScope scope, DateTime fromUtc, DateTime toUtc)
    {
        Guid userId = scope.UserId;
        var period = new MeetingHistoryFilter(fromUtc, toUtc, Type: null, DepartmentId: null, Search: null);
        IQueryable<Guid> visibleIds = VisibleEndedMeetings(scope with { IncludesSecret = false }, period).Select(m => m.Id);

        return context.Meetings
            .Where(m => visibleIds.Contains(m.Id)
                || (m.Status == MeetingStatus.Ended && m.Type != MeetingType.Secret
                    && m.StartedAt >= fromUtc && m.StartedAt < toUtc
                    && m.Participants.Any(p => p.UserId == userId && p.SummarySharedAt != null)));
    }

    private IQueryable<Meeting> WithReadySummary(IQueryable<Meeting> meetings)
    {
        return meetings.Where(m => context.MeetingSummaries.Any(s => s.MeetingId == m.Id && s.Status == MeetingSummaryStatus.Ready));
    }




    public async Task<IReadOnlyList<MeetingToRemember>> GetMeetingsToRememberAsync(string model, CancellationToken cancellationToken = default)
    {
        // Şirket filtresi sorgunun tamamında kapanır (iç sorgu dahil); soft delete filtresi çalışır
        return await context.MeetingSummaries
            .IgnoreQueryFilters([QueryFilterNames.Company])
            .Where(s => s.Status == MeetingSummaryStatus.Ready
                && !context.MeetingMemories.Any(memory =>
                    memory.MeetingId == s.MeetingId
                    && memory.Model == model
                    && (s.EditedAt == null || memory.BuiltAt >= s.EditedAt)))
            .OrderByDescending(s => s.ReadyAt)
            .Select(s => new MeetingToRemember(s.CompanyId, s.MeetingId))
            .ToListAsync(cancellationToken);
    }


    // Biten toplantılardan kişinin görebildikleri + filtre. Kural MeetingHistoryPolicy.CanSee ile AYNI (14 Aralık 2026):
    //   Gizli: sadece müdür (katılımcılar da bittikten sonra göremez)
    //   Müdür ve İK: bütün toplantılar
    //   Diğerleri: odaya en az bir kez girdikleri + yöneticisi oldukları departmanın departman toplantıları
    private IQueryable<Meeting> VisibleEndedMeetings(MeetingHistoryScope scope, MeetingHistoryFilter filter)
    {
        IQueryable<Meeting> query = context.Meetings
            .Where(m => m.Status == MeetingStatus.Ended && m.StartedAt >= filter.FromUtc && m.StartedAt < filter.ToUtc);

        if (!scope.IncludesSecret)
        {
            query = query.Where(m => m.Type != MeetingType.Secret);
        }

        if (!scope.SeesAll)
        {
            Guid userId = scope.UserId;
            Guid? managedDepartmentId = scope.ManagedDepartmentId;

            query = query.Where(m =>
                m.Participants.Any(p => p.UserId == userId && p.FirstJoinedAt != null)
                || (managedDepartmentId != null && m.Type == MeetingType.Department && m.DepartmentId == managedDepartmentId));
        }

        if (filter.Type is MeetingType type)
        {
            query = query.Where(m => m.Type == type);
        }

        if (filter.DepartmentId is Guid departmentId)
        {
            query = query.Where(m => m.DepartmentId == departmentId);
        }

        // Başlıkta arama (ILIKE, kişiler listesindeki gibi "%" ve "_" kaçışlı)
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string escaped = filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string pattern = $"%{escaped}%";
            query = query.Where(m => EF.Functions.ILike(m.Title, pattern, "\\"));
        }

        return query;
    }

    private IQueryable<MeetingHistoryRow> ToHistoryRows(IQueryable<Meeting> meetings)
    {
        return meetings.Select(m => new MeetingHistoryRow(
            m.Id,
            m.Title,
            m.Type,
            m.Department != null ? m.Department.Name : null,
            m.CreatedBy.FirstName,
            m.CreatedBy.LastName,
            m.StartedAt,
            m.EndedAt,
            m.EndReason,
            m.Participants.Count(p => p.FirstJoinedAt != null),
            context.WorkTasks.Count(t => t.MeetingId == m.Id && t.ReleasedAt != null)));
    }

}