using ATRIA.Application.Base;
using ATRIA.Application.Features.MeetingSummaries.Results;
using MediatR;

namespace ATRIA.Application.Features.MeetingSummaries.Commands;

// Hepsi toplantı yöneticisinin işidir ve özetin güncel hâlini döner

// Bütün bölümler birlikte gelir; gönderilmeyen bölüm boşaltılmış sayılır
public record EditMeetingSummaryCommand(
    Guid MeetingId, string? Overview, IReadOnlyList<string>? Decisions, IReadOnlyList<string>? Topics, IReadOnlyList<string>? OpenIssues)
    : IRequest<BaseResult<MeetingSummaryResult>>;

public record ShareMeetingSummaryCommand(Guid MeetingId, IReadOnlyList<Guid>? UserIds) : IRequest<BaseResult<MeetingSummaryResult>>;

public record RetryMeetingSummaryCommand(Guid MeetingId) : IRequest<BaseResult<MeetingSummaryResult>>;