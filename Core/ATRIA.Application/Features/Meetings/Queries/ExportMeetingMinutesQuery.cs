using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Tutanak PDF'i (panelde görünenin aynısı)
public record ExportMeetingMinutesQuery(Guid Id) : IRequest<BaseResult<ExportFileResult>>;