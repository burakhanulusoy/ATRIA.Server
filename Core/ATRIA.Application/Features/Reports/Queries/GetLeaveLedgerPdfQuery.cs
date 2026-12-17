using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Yıllık izin defteri, year boşsa bu yıl. İK ve müdür: UserId doluysa tek kişi, boşsa toplu (DepartmentId ile süzülür; her kişi yeni sayfadan)
public record GetLeaveLedgerPdfQuery(Guid? UserId, int? Year, Guid? DepartmentId) : IRequest<BaseResult<ExportFileResult>>;