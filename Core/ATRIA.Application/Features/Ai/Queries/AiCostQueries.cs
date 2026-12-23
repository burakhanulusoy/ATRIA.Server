using ATRIA.Application.Base;
using ATRIA.Application.Features.Ai.Results;
using MediatR;

namespace ATRIA.Application.Features.Ai.Queries;

// Month: ayın herhangi bir günü ("2026-12-01"); boşsa bu ay
public interface IAiCostMonth
{
    DateOnly? Month { get; }
}

public record GetAiCostsQuery(DateOnly? Month) : IRequest<BaseResult<AiCostsResult>>, IAiCostMonth;

public record GetAiCompanyCostQuery(Guid CompanyId, DateOnly? Month) : IRequest<BaseResult<AiCompanyCostDetailResult>>, IAiCostMonth;

public record ExportAiCostsQuery(DateOnly? Month) : IRequest<BaseResult<ExportFileResult>>, IAiCostMonth;