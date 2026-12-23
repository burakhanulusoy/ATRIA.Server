using ATRIA.Application.Base;
using ATRIA.Application.Features.Ai.Results;
using MediatR;

namespace ATRIA.Application.Features.Ai.Queries;

// Uygulama sahibi: bir şirketin durumu ve hakkı
public record GetCompanyAiDetailQuery(Guid CompanyId) : IRequest<BaseResult<CompanyAiDetailResult>>;

// Müdür: kendi şirketi
public record GetCompanyAiQuery : IRequest<BaseResult<CompanyAiResult>>;

public record GetAiConsentTextQuery : IRequest<BaseResult<AiConsentTextResult>>;