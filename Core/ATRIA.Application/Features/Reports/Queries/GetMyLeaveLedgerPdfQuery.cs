using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Yıllık izin defteri, year boşsa bu yıl. Çalışanın kendi defteri (PDF)
public record GetMyLeaveLedgerPdfQuery(int? Year) : IRequest<BaseResult<ExportFileResult>>;