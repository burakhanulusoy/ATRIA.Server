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

}