using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// Giriş yapan kişinin kendi bakiyesi
public record GetMyLeaveBalanceQuery(int Year) : IRequest<BaseResult<LeaveBalanceResult>>;