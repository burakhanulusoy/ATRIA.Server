using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Toplantı görevlerinin kuralları TEK yerde: kime verilir, varsayılan bitiş, kim neyi görür.
public static class MeetingTaskRules
{
    public const int DefaultDueWorkDays = 5;      // Varsayılan bitiş: 5 iş günü sonra (yönetici görev başına değiştirebilir)
    public const int ReasonMaxLength = 500;       // Ret ve iptal isteği gerekçesi

    // Görev sadece şu an ODADA olan birine verilir (onay penceresi anında gelsin), ya da yöneticinin kendisine.
    public static bool CanBeAssignedTo(Meeting meeting, Guid assigneeId, Guid ownerId)
    {
        if (assigneeId == ownerId)
        {
            return true;
        }

        return meeting.Participants.Any(p =>
            p.UserId == assigneeId && p.Status == MeetingParticipantStatus.Admitted && p.IsConnected);
    }

    // Toplantı sürerken listede duran (açık) görev mi? Kaldırılan ve iptal olanlar kapalıdır.
    public static bool IsOpen(WorkTask task)
    {
        return task.MeetingState is MeetingTaskState.Pending or MeetingTaskState.Accepted or MeetingTaskState.Rejected;
    }

    // Varsayılan bitiş tarihi: bugünden sonraki 5. iş günü. Hafta sonu ve şirket tatilleri atlanır
    // (gün hesabı izinlerle aynı yerden: LeaveDayCalculator). holidays en az 1 aylık aralığı kapsamalı.
    public static DateOnly DefaultDueDate(DateOnly today, IReadOnlyDictionary<DateOnly, CompanyHoliday> holidays)
    {
        DateOnly day = today;
        int workDays = 0;
        while (workDays < DefaultDueWorkDays)
        {
            day = day.AddDays(1);
            if (LeaveDayCalculator.GetWorkValue(day, holidays) > 0)
            {
                workDays++;
            }
        }

        return day;
    }

    // Kim neyi görür (14 Aralık 2026 kararı):
    //   İçerideki herkes: görev, kimde, bitiş, durum ("kabul edildi" ya da "yanıt bekleniyor")
    //   Red, ret gerekçesi ve iptal isteği: sadece yönetici ve görevin sahibi.
    //   Başkalarına reddedilen görev "yanıt bekleniyor" görünür (kimse herkesin önünde etiketlenmesin).
    public static MeetingTaskResult ToResult(MeetingTaskRow row, Guid viewerId, bool viewerIsOwner)
    {
        bool isMine = row.AssigneeId == viewerId;
        bool canSeePrivate = isMine || viewerIsOwner;

        return new MeetingTaskResult
        {
            Id = row.Id,
            AssigneeId = row.AssigneeId,
            AssigneeName = $"{row.AssigneeFirstName} {row.AssigneeLastName}",
            Title = row.Title,
            Note = row.Note,
            DueDate = row.DueDate,
            State = row.State == MeetingTaskState.Rejected && !canSeePrivate ? MeetingTaskState.Pending : row.State,
            RejectionReason = canSeePrivate ? row.RejectionReason : null,
            CancelRequestReason = canSeePrivate ? row.CancelRequestReason : null,
            IsMine = isMine,
            CanRespond = isMine && row.State == MeetingTaskState.Pending,
            CanRequestCancel = isMine && !viewerIsOwner && row.State == MeetingTaskState.Accepted && row.CancelRequestReason is null
        };
    }
}