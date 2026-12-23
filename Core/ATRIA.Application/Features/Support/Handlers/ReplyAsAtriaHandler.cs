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
// Giriş yapamayana cevabın METNİ e-postayla gider ve talep hemen çözülür: kişi içeri girip cevap yazamaz.
public class ReplyAsAtriaHandler(
    UserManager<AppUser> userManager,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    SupportNotificationService notificationService,
    ISupportJobScheduler jobScheduler,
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

        bool isGuest = ticket.OpenedById is null;
        if (isGuest && request.Attachments is { Count: > 0 })
        {
            return BaseResult<SupportAdminTicketResult>.Fail("Attachments",
                "Bu kişi Atria'ya giremediği için dosya gönderilemez. Cevabı yazıyla verin.", ErrorType.Validation);
        }

        SupportTicketFlow.AtriaReplied(ticket, now);
        if (request.Resolve || isGuest)
        {
            SupportTicketFlow.Resolve(ticket, now);
        }

        var (message, fileError) = await ticketWriter.SaveMessageAsync(
            ticket, SupportMessageKind.Atria, user, request.Content, request.Attachments, now, isNew: false, cancellationToken);
        if (message is null)
        {
            return BaseResult<SupportAdminTicketResult>.Fail("Attachments", fileError ?? "Dosya eklenemedi.", ErrorType.Validation);
        }

        if (isGuest)
        {
            // Tek ulaşma yolu bu e-posta: kuyruğa giremezse hata gizlenmez, uygulama sahibi görür
            jobScheduler.EnqueueAnswerEmail(message.Id);
            await notificationService.ChangedAsync(ticket, cancellationToken);
        }
        else
        {
            await notificationService.AtriaRepliedAsync(ticket, cancellationToken);
        }

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}