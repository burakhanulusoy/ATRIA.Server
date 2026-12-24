namespace ATRIA.Application.Features.MeetingSummaries.Results;

// Tek başına özet sayfası: özeti paylaşılan ama toplantıya gelmemiş kişi bunu görür (tutanağı ve görevleri göremez)
public record MeetingSummaryPageResult(
    Guid MeetingId, string Title, DateTime StartedAt, int DurationMinutes, string OwnerName, MeetingSummaryResult Summary);