using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Results;

// Tutanaktaki özet. Status Ready değilse listeler boştur, ekranda StatusText yazar.
public record MeetingSummaryResult(
    MeetingSummaryStatus Status,
    string? StatusText,
    DateTime? ReadyAt,
    string? Overview,
    IReadOnlyList<string> Decisions,
    IReadOnlyList<string> Topics,
    IReadOnlyList<string> OpenIssues,
    IReadOnlyList<string> Warnings);