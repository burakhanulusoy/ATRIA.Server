using ATRIA.Application.Base;
using ATRIA.Application.Features.Ai.Results;
using MediatR;

namespace ATRIA.Application.Features.Ai.Queries;

public record GetAiSettingsQuery : IRequest<BaseResult<AiSettingsResult>>;