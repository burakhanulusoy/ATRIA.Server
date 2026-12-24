using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// Onaylayana: karar vermeden önce
public record GetLeaveAdviceQuery(Guid LeaveRequestId) : IRequest<BaseResult<LeaveAdviceResult>>;

// Talep açana: göndermeden önce
public record PreviewLeaveAdviceQuery(DateOnly StartDate, DateOnly EndDate) : IRequest<BaseResult<LeaveAdviceResult>>;