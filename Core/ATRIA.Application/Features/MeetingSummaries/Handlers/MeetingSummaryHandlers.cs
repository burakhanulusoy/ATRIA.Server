using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.MeetingSummaries.Commands;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Application.Features.MeetingSummaries.Queries;
using ATRIA.Application.Features.MeetingSummaries.Results;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.MeetingSummaries.Handlers;

// Tutanağı görebilen herkes ve özeti paylaşılan kişi. Göremeyene toplantı yokmuş gibi 404.
public class GetMeetingSummaryHandler(
    MeetingHistoryAccess historyAccess,
    IRepository<Meeting> meetingRepository,
    MeetingSummaryReader reader) : IRequestHandler<GetMeetingSummaryQuery, BaseResult<MeetingSummaryPageResult>>
{
    public async Task<BaseResult<MeetingSummaryPageResult>> Handle(GetMeetingSummaryQuery request, CancellationToken cancellationToken)
    {
        MeetingHistoryViewer? viewer = await historyAccess.LoadViewerAsync();
        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId, m => m.Participants, m => m.Owner);

        if (viewer is null || meeting is null || !MeetingHistoryPolicy.CanSeeSummary(meeting, viewer))
        {
            return BaseResult<MeetingSummaryPageResult>.NotFound("Özet bulunamadı.");
        }

        MeetingSummaryResult? summary = await reader.FindAsync(meeting, viewer.UserId, cancellationToken);
        if (summary is null)
        {
            return BaseResult<MeetingSummaryPageResult>.NotFound("Özet bulunamadı.");
        }

        return BaseResult<MeetingSummaryPageResult>.Success(new MeetingSummaryPageResult(
            meeting.Id,
            meeting.Title,
            meeting.StartedAt,
            MeetingHistoryDates.DurationMinutes(meeting.StartedAt, meeting.EndedAt),
            meeting.Owner.FullName,
            summary));
    }
}

// Eski hâli saklanmaz, işlem kaydına içeriği yazılmaz. Asistan sohbetindeki kartlar yeni hâlini alır.
public class EditMeetingSummaryHandler(
    MeetingSummaryOwnerGuard guard,
    MeetingSummaryCodec codec,
    MeetingSummaryMessenger messenger,
    MeetingSummaryReader reader,
    MeetingNotificationService notifications,
    IMeetingNotesScheduler scheduler,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<EditMeetingSummaryCommand, BaseResult<MeetingSummaryResult>>
{
    public async Task<BaseResult<MeetingSummaryResult>> Handle(EditMeetingSummaryCommand request, CancellationToken cancellationToken)
    {
        (MeetingMinutesAccess access, MeetingSummary? summary) = await guard.LoadAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingSummaryResult>();
        }

        if (summary!.Status != MeetingSummaryStatus.Ready)
        {
            return BaseResult<MeetingSummaryResult>.Conflict("Düzeltilecek bir özet yok.");
        }

        if (!MeetingSummaryRules.CanEdit(summary, DateTime.UtcNow))
        {
            return BaseResult<MeetingSummaryResult>.Conflict("Düzeltme süresi doldu, özet kesinleşti.");
        }

        Meeting meeting = access.Meeting;
        MeetingSummaryContent content = codec.Read(summary.Content!, meeting.Id) with
        {
            Overview = request.Overview!.Trim(),
            Decisions = Clean(request.Decisions),
            Topics = Clean(request.Topics),
            OpenIssues = Clean(request.OpenIssues)
        };

        summary.Content = codec.Write(content, meeting.Id);
        summary.EditedById = access.Viewer.UserId;
        summary.EditedAt = DateTime.UtcNow;

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.MeetingSummaryEdited,
            TargetType = AuditTargetType.Meeting,
            TargetId = meeting.Id,
            TargetName = meeting.Title
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await messenger.ReplaceAsync(meeting, content, summary.ReadyAt!.Value, cancellationToken);
        scheduler.ScheduleMemory(meeting.CompanyId, meeting.Id);
        await notifications.NotesChangedAsync(meeting);

        return BaseResult<MeetingSummaryResult>.Success((await reader.FindAsync(meeting, access.Viewer.UserId, cancellationToken))!);
    }

    // Boş bırakılan satırlar silinmiş sayılır
    private static List<string> Clean(IReadOnlyList<string>? items)
    {
        return (items ?? [])
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .ToList();
    }
}

// Davet edilip gelmeyenlerle. Süresi yoktur, geri alınmaz: kişi okumuş olabilir. Zaten paylaşılana ikinci mesaj gitmez.
public class ShareMeetingSummaryHandler(
    MeetingSummaryOwnerGuard guard,
    IMeetingReadService meetingReadService,
    MeetingSummaryMessenger messenger,
    MeetingSummaryReader reader,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<ShareMeetingSummaryCommand, BaseResult<MeetingSummaryResult>>
{
    public async Task<BaseResult<MeetingSummaryResult>> Handle(ShareMeetingSummaryCommand request, CancellationToken cancellationToken)
    {
        (MeetingMinutesAccess access, MeetingSummary? summary) = await guard.LoadAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingSummaryResult>();
        }

        if (summary!.Status != MeetingSummaryStatus.Ready)
        {
            return BaseResult<MeetingSummaryResult>.Conflict("Paylaşılacak bir özet yok.");
        }

        Meeting meeting = access.Meeting;
        HashSet<Guid> chosenIds = request.UserIds!.ToHashSet();
        List<MeetingParticipant> chosen = meeting.Participants
            .Where(p => chosenIds.Contains(p.UserId) && MeetingHistoryPolicy.IsAbsentInvitee(p))
            .ToList();
        if (chosen.Count != chosenIds.Count)
        {
            return BaseResult<MeetingSummaryResult>.Fail(
                nameof(request.UserIds), "Özet sadece davet edilip gelmeyenlerle paylaşılabilir.", ErrorType.Validation);
        }

        List<MeetingParticipant> added = chosen.Where(p => p.SummarySharedAt is null).ToList();
        if (added.Count > 0)
        {
            await ShareAsync(meeting, added, cancellationToken);
        }

        return BaseResult<MeetingSummaryResult>.Success((await reader.FindAsync(meeting, access.Viewer.UserId, cancellationToken))!);
    }

    private async Task ShareAsync(Meeting meeting, List<MeetingParticipant> added, CancellationToken cancellationToken)
    {
        HashSet<Guid> addedIds = added.Select(p => p.UserId).ToHashSet();
        DateTime now = DateTime.UtcNow;
        added.ForEach(p => p.SummarySharedAt = now);

        IReadOnlyList<MeetingMinutesParticipantRow> people = await meetingReadService.GetMinutesParticipantsAsync(meeting.Id, cancellationToken);
        IEnumerable<string> names = people.Where(p => addedIds.Contains(p.UserId)).Select(p => $"{p.FirstName} {p.LastName}");

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.MeetingSummaryShared,
            TargetType = AuditTargetType.Meeting,
            TargetId = meeting.Id,
            TargetName = meeting.Title,
            Summary = $"Paylaşılan: {string.Join(", ", names)}"
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await messenger.SendSharedAsync(meeting, meeting.Owner.FirstName, addedIds);
    }
}

// Konuşma metni en fazla 24 saat durur; silindiyse özet artık çıkarılamaz
public class RetryMeetingSummaryHandler(
    MeetingSummaryOwnerGuard guard,
    IMeetingNotePartStore partStore,
    IMeetingNotesScheduler scheduler,
    MeetingSummaryReader reader,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<RetryMeetingSummaryCommand, BaseResult<MeetingSummaryResult>>
{
    public async Task<BaseResult<MeetingSummaryResult>> Handle(RetryMeetingSummaryCommand request, CancellationToken cancellationToken)
    {
        (MeetingMinutesAccess access, MeetingSummary? summary) = await guard.LoadAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingSummaryResult>();
        }

        if (summary!.Status != MeetingSummaryStatus.Failed)
        {
            return BaseResult<MeetingSummaryResult>.Conflict("Yeniden denenecek bir özet yok.");
        }

        Meeting meeting = access.Meeting;
        if (!await partStore.HasAnyAsync(meeting.Id, cancellationToken))
        {
            return BaseResult<MeetingSummaryResult>.Conflict("Konuşma metni silindiği için özet artık çıkarılamaz.");
        }

        summary.Status = MeetingSummaryStatus.Preparing;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        scheduler.ScheduleSummary(meeting.CompanyId, meeting.Id, attempt: 1, TimeSpan.Zero);
        await notifications.NotesChangedAsync(meeting);

        return BaseResult<MeetingSummaryResult>.Success((await reader.FindAsync(meeting, access.Viewer.UserId, cancellationToken))!);
    }
}