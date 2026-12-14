using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// GET /api/meetings/history?from=&to=&type=&departmentId=&search=&page=
// Biten toplantılar, en yeni üstte, 10'arlı sayfa. Görünürlük MeetingHistoryPolicy'de.
public record GetMeetingHistoryQuery(
    DateOnly? From,
    DateOnly? To,
    MeetingType? Type,
    Guid? DepartmentId,
    string? Search,
    int? Page) : IRequest<BaseResult<PagedResult<MeetingHistoryItemResult>>>, IMeetingHistoryQuery;