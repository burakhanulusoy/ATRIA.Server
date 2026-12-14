using ATRIA.Application.Base;
using ATRIA.Application.Features.Calls.Results;
using MediatR;

namespace ATRIA.Application.Features.Calls.Queries;

// Kişinin şu an çalan ya da süren araması (yoksa data: null)
public record GetCurrentCallQuery : IRequest<BaseResult<CurrentCallResult?>>;