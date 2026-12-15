using ATRIA.Application.Base;
using ATRIA.Application.Features.Reports.Results;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// "Bugünün akışı": giriş yapan kişinin bugünkü mesaisi, şu ana kadar. Sadece kişinin kendisi görür.
public record GetMyTodayActivityQuery : IRequest<BaseResult<TodayActivityResult>>;