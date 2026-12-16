using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Şirket raporunun kişi bazında Excel'i ("Kişiler" ve "Günlük döküm"). Dönem, süzgeç ve yetki ekrandakiyle aynı.
public record GetCompanyReportExcelQuery(DateOnly? From, DateOnly? To, Guid? DepartmentId) : IRequest<BaseResult<ExportFileResult>>;