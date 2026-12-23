using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Müşteri "Sorun çözüldü" der
public class ResolveSupportTicketHandler(
    ISupportTicketStore ticketStore,
    SupportTicketResultBuilder resultBuilder,
    SupportNotificationService notificationService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ResolveSupportTicketCommand, BaseResult<SupportTicketDetailResult>>
{
    public async Task<BaseResult<SupportTicketDetailResult>> Handle(ResolveSupportTicketCommand request, CancellationToken cancellationToken)
    {
        SupportScope scope = SupportAccess.ScopeFor(currentUser);
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, scope, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<SupportTicketDetailResult>.NotFound(SupportTexts.TicketNotFound);
        }

        if (ticket.Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
        {
            return BaseResult<SupportTicketDetailResult>.Conflict(SupportTexts.AlreadyResolved);
        }

        SupportTicketFlow.Resolve(ticket, DateTime.UtcNow);
        if (ticket.OpenedById == currentUser.UserId)
        {
            ticket.HasUnreadReply = false;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notificationService.ChangedAsync(ticket, cancellationToken);

        return BaseResult<SupportTicketDetailResult>.Success(
            await resultBuilder.ForCustomerAsync(ticket, scope, currentUser.UserId, cancellationToken));
    }
}