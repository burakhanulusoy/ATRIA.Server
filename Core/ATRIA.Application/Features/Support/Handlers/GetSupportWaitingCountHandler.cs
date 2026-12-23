using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Uygulama sahibinin menüsündeki sayı: cevap bekleyen talepler
public class GetSupportWaitingCountHandler(ISupportTicketStore ticketStore)
    : IRequestHandler<GetSupportWaitingCountQuery, BaseResult<SupportWaitingCountResult>>
{
    public async Task<BaseResult<SupportWaitingCountResult>> Handle(GetSupportWaitingCountQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<SupportTicketStatus, int> counts = await ticketStore.GetStatusCountsAsync(SupportScope.ForOwner, cancellationToken);
        int urgent = await ticketStore.CountUrgentWaitingAsync(cancellationToken);

        return BaseResult<SupportWaitingCountResult>.Success(
            new SupportWaitingCountResult(counts.GetValueOrDefault(SupportTicketStatus.WaitingForAtria), urgent));
    }
}