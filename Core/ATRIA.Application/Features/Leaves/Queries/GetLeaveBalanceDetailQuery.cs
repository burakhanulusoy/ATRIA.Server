using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// Bir kişinin bakiyesi + o yılın düzeltmeleri + yıllık hak değişiklikleri (İK ekranı ve kişinin kendisi)
public record GetLeaveBalanceDetailQuery(Guid UserId, int Year) : IRequest<BaseResult<LeaveBalanceDetailResult>>;