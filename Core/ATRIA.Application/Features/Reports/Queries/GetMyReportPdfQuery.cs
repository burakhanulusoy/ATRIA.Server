using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Raporum PDF'i ("PDF indir"). Dönem kuralları Raporum ile aynı (ReportPeriod).
public record GetMyReportPdfQuery(DateOnly? From, DateOnly? To) : IRequest<BaseResult<ExportFileResult>>;