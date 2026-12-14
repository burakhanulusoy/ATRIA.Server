using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// GET /api/meetings/history/export (liste ekranıyla aynı filtreler, sayfasız): iki sayfalı Excel
public record ExportMeetingHistoryQuery(
    DateOnly? From,
    DateOnly? To,
    MeetingType? Type,
    Guid? DepartmentId,
    string? Search) : IRequest<BaseResult<ExportFileResult>>, IMeetingHistoryQuery;