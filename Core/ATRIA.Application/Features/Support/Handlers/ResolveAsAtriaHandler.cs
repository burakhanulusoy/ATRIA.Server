using ATRIA.Application.Base;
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

// Uygulama sahibi cevap yazmadan "Çözüldü yap" der
public class ResolveAsAtriaHandler(
    ISupportTicketStore ticketStore,
    SupportTicketResultBuilder resultBuilder,
    SupportNotificationService notificationService,
    IUnitOfWork unitOfWork) : IRequestHandler<ResolveAsAtriaCommand, BaseResult<SupportAdminTicketResult>>
{
    public async Task<BaseResult<SupportAdminTicketResult>> Handle(ResolveAsAtriaCommand request, CancellationToken cancellationToken)
    {
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportScope.ForOwner, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<SupportAdminTicketResult>.NotFound(SupportTexts.TicketNotFound);
        }

        if (ticket.Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
        {
            return BaseResult<SupportAdminTicketResult>.Conflict(SupportTexts.AlreadyResolved);
        }

        SupportTicketFlow.Resolve(ticket, DateTime.UtcNow);
        ticket.HasUnreadReply = ticket.OpenedById is not null;   // Açan kişi listede yeni bir şey olduğunu görsün
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notificationService.ResolvedByAtriaAsync(ticket, cancellationToken);

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}