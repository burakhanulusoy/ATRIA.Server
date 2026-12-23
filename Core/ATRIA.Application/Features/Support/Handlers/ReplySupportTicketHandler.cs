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
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Support.Handlers;

// Müşteri cevap yazar. Çözülmüş talebe yazarsa talep yeniden açılır ("Sorun devam ediyor").
public class ReplySupportTicketHandler(
    UserManager<AppUser> userManager,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    SupportNotificationService notificationService,
    SupportTicketResultBuilder resultBuilder,
    ICurrentUserService currentUser) : IRequestHandler<ReplySupportTicketCommand, BaseResult<SupportTicketDetailResult>>
{
    public async Task<BaseResult<SupportTicketDetailResult>> Handle(ReplySupportTicketCommand request, CancellationToken cancellationToken)
    {
        SupportScope scope = SupportAccess.ScopeFor(currentUser);
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId.ToString() ?? string.Empty);
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, scope, cancellationToken);
        if (user is null || ticket is null)
        {
            return BaseResult<SupportTicketDetailResult>.NotFound(SupportTexts.TicketNotFound);
        }

        DateTime now = DateTime.UtcNow;
        if (SupportTicketFlow.IsClosed(ticket, now))
        {
            return BaseResult<SupportTicketDetailResult>.Conflict(SupportTexts.TicketClosed);
        }

        bool turnChanged = ticket.Status != SupportTicketStatus.WaitingForAtria;
        SupportTicketFlow.CustomerWrote(ticket, now);
        if (ticket.OpenedById == user.Id)
        {
            ticket.HasUnreadReply = false;   // Cevap yazan, öncekileri okumuştur
        }

        var (_, fileError) = await ticketWriter.SaveMessageAsync(
            ticket, SupportMessageKind.Customer, user, request.Content, request.Attachments, now, isNew: false, cancellationToken);
        if (fileError is not null)
        {
            return BaseResult<SupportTicketDetailResult>.Fail("Attachments", fileError, ErrorType.Validation);
        }

        await notificationService.CustomerWroteAsync(ticket, isNew: false, turnChanged, cancellationToken);

        return BaseResult<SupportTicketDetailResult>.Success(await resultBuilder.ForCustomerAsync(ticket, scope, user.Id, cancellationToken));
    }
}