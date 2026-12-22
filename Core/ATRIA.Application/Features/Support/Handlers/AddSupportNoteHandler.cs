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

// İç not. Talebin KENDİSİ değişmez (durum, son hareket, okunmadı): müşteri not yazıldığını hiçbir yerden anlamaz.
// Kapanmış talebe de not yazılabilir.
public class AddSupportNoteHandler(
    UserManager<AppUser> userManager,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    SupportTicketResultBuilder resultBuilder,
    ICurrentUserService currentUser) : IRequestHandler<AddSupportNoteCommand, BaseResult<SupportAdminTicketResult>>
{
    public async Task<BaseResult<SupportAdminTicketResult>> Handle(AddSupportNoteCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId.ToString() ?? string.Empty);
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportScope.ForOwner, cancellationToken);
        if (user is null || ticket is null)
        {
            return BaseResult<SupportAdminTicketResult>.NotFound(SupportTexts.TicketNotFound);
        }

        await ticketWriter.SaveMessageAsync(
            ticket, SupportMessageKind.InternalNote, user, request.Content, files: null, DateTime.UtcNow, isNew: false, cancellationToken);

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}