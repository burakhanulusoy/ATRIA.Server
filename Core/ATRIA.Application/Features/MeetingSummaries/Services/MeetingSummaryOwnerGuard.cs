using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Özeti düzeltme, paylaşma ve yeniden denemenin ortak kontrolü: sadece toplantının son yöneticisi
public class MeetingSummaryOwnerGuard(MeetingHistoryAccess historyAccess, IRepository<MeetingSummary> summaryRepository)
{
    // Access.IsAllowed ise Summary doludur (takip edilir: değiştirilip kaydedilebilir)
    public async Task<(MeetingMinutesAccess Access, MeetingSummary? Summary)> LoadAsync(Guid meetingId)
    {
        MeetingMinutesAccess access = await historyAccess.LoadEndedMeetingAsync(meetingId);
        if (!access.IsAllowed)
        {
            return (access, null);
        }

        if (access.Meeting.OwnerId != access.Viewer.UserId)
        {
            return (MeetingMinutesAccess.Deny("Bunu toplantının yöneticisi yapabilir.", ErrorType.Forbidden), null);
        }

        MeetingSummary? summary = await summaryRepository.GetFirstAsync(s => s.MeetingId == meetingId);
        return summary is null
            ? (MeetingMinutesAccess.Deny("Bu toplantıda not alınmadı.", ErrorType.NotFound), null)
            : (access, summary);
    }
}