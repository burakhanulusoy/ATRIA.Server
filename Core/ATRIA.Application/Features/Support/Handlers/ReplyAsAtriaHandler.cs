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

// Uygulama sahibi cevaplar; isterse aynı anda çözüldü yapar. Müşteri cevabı "Atria Destek" adıyla görür.
public class ReplyAsAtriaHandler(
    UserManager<AppUser> userManager,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    SupportTicketResultBuilder resultBuilder,
    ICurrentUserService currentUser) : IRequestHandler<ReplyAsAtriaCommand, BaseResult<SupportAdminTicketResult>>
{
    public async Task<BaseResult<SupportAdminTicketResult>> Handle(ReplyAsAtriaCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId.ToString() ?? string.Empty);
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportScope.ForOwner, cancellationToken);
        if (user is null || ticket is null)
        {
            return BaseResult<SupportAdminTicketResult>.NotFound(SupportTexts.TicketNotFound);
        }

        DateTime now = DateTime.UtcNow;
        if (SupportTicketFlow.IsClosed(ticket, now))
        {
            return BaseResult<SupportAdminTicketResult>.Conflict("Bu talep kapandı, artık yazılamaz.");
        }

        SupportTicketFlow.AtriaReplied(ticket, now);
        if (request.Resolve)
        {
            SupportTicketFlow.Resolve(ticket, now);
        }

        string? fileError = await ticketWriter.SaveMessageAsync(
            ticket, SupportMessageKind.Atria, user, request.Content, request.Attachments, now, isNew: false, cancellationToken);
        if (fileError is not null)
        {
            return BaseResult<SupportAdminTicketResult>.Fail("Attachments", fileError, ErrorType.Validation);
        }

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}