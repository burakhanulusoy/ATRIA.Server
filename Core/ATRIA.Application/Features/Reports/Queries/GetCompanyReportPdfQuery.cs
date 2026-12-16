using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Şirket raporunun PDF'i (tasarımdaki ekranın aynısı). Dönem, süzgeç ve yetki ekrandakiyle aynı.
public record GetCompanyReportPdfQuery(DateOnly? From, DateOnly? To, Guid? DepartmentId) : IRequest<BaseResult<ExportFileResult>>;