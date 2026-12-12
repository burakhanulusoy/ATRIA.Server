using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// "İzinlerim" sağ paneli: bekleyenler, önümüzdeki onaylılar, son 30 günde reddedilenler
public record GetMyLeaveSummaryQuery : IRequest<BaseResult<LeaveSummaryResult>>;
