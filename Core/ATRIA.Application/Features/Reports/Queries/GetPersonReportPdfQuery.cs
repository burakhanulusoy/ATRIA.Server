using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Yöneticinin kişi raporunun PDF'i ("Çalışma Raporu"). Kurallar ekrandaki kişi raporuyla aynı.
public record GetPersonReportPdfQuery(Guid UserId, DateOnly? From, DateOnly? To) : IRequest<BaseResult<ExportFileResult>>;