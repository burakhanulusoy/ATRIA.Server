using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Yıllık izin defteri, year boşsa bu yıl. İK ve müdür: "Özet" ve "İzin kayıtları" sayfaları
public record GetLeaveLedgerExcelQuery(int? Year, Guid? DepartmentId) : IRequest<BaseResult<ExportFileResult>>;