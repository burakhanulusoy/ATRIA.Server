using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Application.Features.WorkTasks.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;

namespace ATRIA.Application.Features.Meetings.Services;

// Tutanağı bakan kişinin yetkisine göre hazırlar. Panel (GET /minutes) ve PDF AYNI içeriği kullanır:
// PDF'te panelde görünmeyen hiçbir şey olmaz.
public class MeetingMinutesBuilder(
    IMeetingReadService meetingReadService,
    MeetingSummaryReader summaryReader,
    IMapper mapper)
{
    // meeting: MeetingHistoryAccess.LoadEndedMeetingAsync'in yüklediği toplantı (departman, açan ve yönetici dahil)
    public async Task<MeetingMinutesResult> BuildAsync(Meeting meeting, MeetingHistoryViewer viewer, CancellationToken cancellationToken)
    {
        IReadOnlyList<MeetingMinutesParticipantRow> participants = await meetingReadService.GetMinutesParticipantsAsync(meeting.Id, cancellationToken);
        IReadOnlyList<MeetingMinutesTaskRow> tasks = await meetingReadService.GetMinutesTasksAsync(meeting.Id, cancellationToken);

        bool showsAllEvents = MeetingHistoryPolicy.CanSeeAllTaskEvents(meeting, viewer);

        // Olaylar sadece görebildiği görevler için okunur: hepsi (yönetim) ya da kendi görevleri
        List<Guid> taskIdsWithEvents = tasks
            .Where(t => showsAllEvents || t.AssigneeId == viewer.UserId)
            .Select(t => t.Id)
            .ToList();
        IReadOnlyList<WorkTaskHistoryRow> events = await meetingReadService.GetTaskHistoriesAsync(taskIdsWithEvents, cancellationToken);
        ILookup<Guid, WorkTaskHistoryRow> eventsByTask = events.ToLookup(e => e.WorkTaskId);

        DateOnly today = AppTimeZone.TodayInTurkey();

        return new MeetingMinutesResult
        {
            Id = meeting.Id,
            Title = meeting.Title,
            Type = meeting.Type,
            DepartmentName = meeting.Department?.Name,
            CreatedByName = meeting.CreatedBy.FullName,
            OwnerName = meeting.Owner.FullName,
            StartedAt = meeting.StartedAt,
            EndedAt = meeting.EndedAt,
            DurationMinutes = MeetingHistoryDates.DurationMinutes(meeting.StartedAt, meeting.EndedAt),
            EndReason = meeting.EndReason,
            ShowsAllTaskEvents = showsAllEvents,
            Summary = await summaryReader.FindAsync(meeting, viewer.UserId, cancellationToken),
            Participants = BuildParticipants(participants),
            Tasks = tasks.Select(t => BuildTask(t, viewer, showsAllEvents, eventsByTask[t.Id].ToList(), today)).ToList()
        };
    }

    // Katılanlar (ilk giriş sırasıyla), sonra çıkarılanlar, sonra davet edilip gelmeyenler.
    // Davetsiz gelip içeri alınmayanlar (bekleme odasında kalan, isteği reddedilen) tutanakta yok.
    private static List<MeetingMinutesParticipantResult> BuildParticipants(IReadOnlyList<MeetingMinutesParticipantRow> rows)
    {
        var results = new List<MeetingMinutesParticipantResult>();
        foreach (MeetingMinutesParticipantRow row in rows)
        {
            MeetingAttendance? attendance = GetAttendance(row);
            if (attendance is null)
            {
                continue;
            }

            results.Add(new MeetingMinutesParticipantResult
            {
                UserId = row.UserId,
                FullName = $"{row.FirstName} {row.LastName}",
                Title = row.Title,
                Attendance = attendance.Value,
                FirstJoinedAt = row.FirstJoinedAt,
                ConnectedMinutes = MeetingHistoryDates.ConnectedMinutes(row.ConnectedSeconds, row.FirstJoinedAt)
            });
        }

        // Sıralama kararlı: aynı gruptakiler sorgudaki sırada (ilk giriş, sonra ad) kalır
        return results.OrderBy(r => r.Attendance).ToList();
    }

    private static MeetingAttendance? GetAttendance(MeetingMinutesParticipantRow row)
    {
        if (row.FirstJoinedAt is not null)
        {
            return row.Status == MeetingParticipantStatus.Removed ? MeetingAttendance.Removed : MeetingAttendance.Attended;
        }

        // Hiç girmedi: davet edildiyse (daveti reddettiyse de) "davet edildi, katılmadı"
        return row.InvitedById is not null ? MeetingAttendance.Absent : null;
    }

    // Görevin son hâli CANLI: kişiye düştüyse Görevlerim'deki şu anki durumu. Olaylar yetkiye göre.
    private MeetingMinutesTaskResult BuildTask(
        MeetingMinutesTaskRow row, MeetingHistoryViewer viewer, bool showsAllEvents, List<WorkTaskHistoryRow> events, DateOnly today)
    {
        bool released = row.ReleasedAt is not null;

        IReadOnlyList<WorkTaskHistoryRow> visibleEvents = [];
        if (showsAllEvents)
        {
            visibleEvents = events;
        }
        else if (row.AssigneeId == viewer.UserId)
        {
            visibleEvents = MeetingHistoryPolicy.OwnEvents(events);
        }

        return new MeetingMinutesTaskResult
        {
            Id = row.Id,
            Title = row.Title,
            Note = row.Note,
            AssigneeId = row.AssigneeId,
            AssigneeName = $"{row.AssigneeFirstName} {row.AssigneeLastName}",
            DueDate = row.DueDate,
            State = row.State,
            Status = released ? row.Status : null,
            IsOverdue = released && WorkTaskRules.IsOverdue(row.Status, row.DueDate, today),
            CompletedAt = released ? row.CompletedAt : null,
            CompletedLate = released && WorkTaskRules.CompletedLate(row.CompletedAt, row.DueDate),
            Events = mapper.Map<List<MeetingMinutesEventResult>>(visibleEvents)
        };
    }
}