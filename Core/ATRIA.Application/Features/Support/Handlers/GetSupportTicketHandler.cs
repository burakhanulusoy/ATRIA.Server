using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

public class GetSupportTicketHandler(
    ISupportTicketStore ticketStore,
    SupportTicketResultBuilder resultBuilder,
    ICurrentUserService currentUser) : IRequestHandler<GetSupportTicketQuery, BaseResult<SupportTicketDetailResult>>
{
    public async Task<BaseResult<SupportTicketDetailResult>> Handle(GetSupportTicketQuery request, CancellationToken cancellationToken)
    {
        SupportScope scope = SupportAccess.ScopeFor(currentUser);
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, scope, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<SupportTicketDetailResult>.NotFound(SupportTexts.TicketNotFound);
        }

        return BaseResult<SupportTicketDetailResult>.Success(
            await resultBuilder.ForCustomerAsync(ticket, scope, currentUser.UserId, cancellationToken));
    }
}