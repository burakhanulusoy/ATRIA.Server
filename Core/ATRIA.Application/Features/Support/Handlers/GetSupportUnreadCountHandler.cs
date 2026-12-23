using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Application.Features.Support.Results;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Müdür ve İK'nın menüsündeki sayı: kendi açtığı taleplerde okumadığı cevaplar (listedeki mavi noktalar)
public class GetSupportUnreadCountHandler(
    ISupportTicketStore ticketStore,
    ICurrentUserService currentUser) : IRequestHandler<GetSupportUnreadCountQuery, BaseResult<SupportUnreadCountResult>>
{
    public async Task<BaseResult<SupportUnreadCountResult>> Handle(GetSupportUnreadCountQuery request, CancellationToken cancellationToken)
    {
        int count = await ticketStore.CountUnreadAsync(currentUser.UserId ?? Guid.Empty, cancellationToken);
        return BaseResult<SupportUnreadCountResult>.Success(new SupportUnreadCountResult(count));
    }
}