using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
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
                m.Participants.Where(p => p.UserId == userId).Select(p => (MeetingParticipantStatus?)p.Status).FirstOrDefault()))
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
}