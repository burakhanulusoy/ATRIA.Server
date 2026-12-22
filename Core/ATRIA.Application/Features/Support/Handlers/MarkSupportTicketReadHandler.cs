using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Listedeki mavi nokta söner. Sadece talebi AÇAN okuyunca: müdür, İK'nın talebine bakınca İK'nın noktası kaybolmasın.
public class MarkSupportTicketReadHandler(
    ISupportTicketStore ticketStore,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<MarkSupportTicketReadCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(MarkSupportTicketReadCommand request, CancellationToken cancellationToken)
    {
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportAccess.ScopeFor(currentUser), cancellationToken);
        if (ticket is null)
        {
            return BaseResult<object>.NotFound(SupportTexts.TicketNotFound);
        }

        if (ticket.HasUnreadReply && ticket.OpenedById == currentUser.UserId)
        {
            ticket.HasUnreadReply = false;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return BaseResult<object>.Success();
    }
}