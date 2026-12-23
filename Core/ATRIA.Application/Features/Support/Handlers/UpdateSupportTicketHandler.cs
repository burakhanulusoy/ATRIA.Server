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

// Yanlış seçilmiş konu ve önceliği uygulama sahibi düzeltir
public class UpdateSupportTicketHandler(
    ISupportTicketStore ticketStore,
    SupportTicketResultBuilder resultBuilder,
    SupportNotificationService notificationService,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateSupportTicketCommand, BaseResult<SupportAdminTicketResult>>
{
    public async Task<BaseResult<SupportAdminTicketResult>> Handle(UpdateSupportTicketCommand request, CancellationToken cancellationToken)
    {
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportScope.ForOwner, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<SupportAdminTicketResult>.NotFound(SupportTexts.TicketNotFound);
        }

        // "Giriş yapamayan" konusu sadece giriş sayfasındaki formdan gelen taleplerde kalabilir
        if (request.Topic == SupportTopic.LoginProblem && ticket.OpenedById is not null)
        {
            return BaseResult<SupportAdminTicketResult>.Fail("Topic", "Bu konu sadece giriş yapamayanların taleplerinde kullanılır.", ErrorType.Validation);
        }

        ticket.Topic = request.Topic;
        ticket.Priority = request.Priority;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notificationService.ChangedAsync(ticket, cancellationToken);

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}