using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Yanlış seçilmiş konu ve önceliği uygulama sahibi düzeltir
public class UpdateSupportTicketHandler(
    ISupportTicketStore ticketStore,
    SupportTicketResultBuilder resultBuilder,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateSupportTicketCommand, BaseResult<SupportAdminTicketResult>>
{
    public async Task<BaseResult<SupportAdminTicketResult>> Handle(UpdateSupportTicketCommand request, CancellationToken cancellationToken)
    {
        SupportTicket? ticket = await ticketStore.FindAsync(request.TicketId, SupportScope.ForOwner, cancellationToken);
        if (ticket is null)
        {
            return BaseResult<SupportAdminTicketResult>.NotFound(SupportTexts.TicketNotFound);
        }

        ticket.Topic = request.Topic;
        ticket.Priority = request.Priority;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<SupportAdminTicketResult>.Success(await resultBuilder.ForOwnerAsync(ticket, cancellationToken));
    }
}