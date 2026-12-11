using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

public record GetWorkInfoQuery(Guid Id) : IRequest<BaseResult<WorkInfoResult>>;