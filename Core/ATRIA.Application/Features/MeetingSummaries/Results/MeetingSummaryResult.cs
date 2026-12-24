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
    IReadOnlyList<string> Warnings,
    string? EditedByName,                 // Doluysa "Atria Asistan hazırladı" yerine "Zeynep Arslan düzeltti"
    DateTime? EditedAt,
    MeetingSummaryOwnerView? Owner);      // Sadece toplantının yöneticisinde

public record MeetingSummaryOwnerView(
    bool CanEdit,
    DateTime? EditUntil,                  // UTC. Geçtiyse "Özet kesinleşti"
    bool CanRetry,                        // "Yeniden dene": özet çıkarılamadı ve konuşma metni hâlâ duruyor
    IReadOnlyList<MeetingAbsenteeResult> Absentees);

// Davet edilip gelmeyen kişi. SharedAt doluysa özet onunla paylaşılmıştır.
public record MeetingAbsenteeResult(Guid UserId, string FullName, string Title, DateTime? SharedAt);