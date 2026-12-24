using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.MeetingMemories.Models;

// Sorunun cevabı olabilecek, soranın GÖREBİLDİĞİ bir toplantı.
// CanOpenMinutes false: özet onunla paylaşıldı ama tutanağı göremez. Tasks o zaman boştur.
public record RememberedMeeting(
    Meeting Meeting, MeetingSummaryContent Summary, IReadOnlyList<MeetingMinutesTaskRow> Tasks, bool CanOpenMinutes);