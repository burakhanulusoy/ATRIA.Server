using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Support.Handlers;

// Müdür ya da İK yeni talep açar. Açıklama ilk mesaj olarak yazılır.
public class CreateSupportTicketHandler(
    UserManager<AppUser> userManager,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    IRequestContext requestContext,
    ICurrentUserService currentUser) : IRequestHandler<CreateSupportTicketCommand, BaseResult<SupportTicketCreatedResult>>
{
    public async Task<BaseResult<SupportTicketCreatedResult>> Handle(CreateSupportTicketCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId.ToString() ?? string.Empty);
        if (user is null || currentUser.CompanyId is null)
        {
            return BaseResult<SupportTicketCreatedResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        bool isManager = currentUser.IsInRole(RoleNames.Manager);
        if (request.Topic == SupportTopic.Subscription && !isManager)
        {
            return BaseResult<SupportTicketCreatedResult>.Fail("Topic", "Abonelik konusunda sadece müdür talep açabilir.", ErrorType.Validation);
        }

        // Sınır şirketin bütün taleplerini sayar, İK'nınkiler dahil
        IReadOnlyDictionary<SupportTicketStatus, int> counts = await ticketStore.GetStatusCountsAsync(SupportScope.ForManager, cancellationToken);
        int openCount = counts.GetValueOrDefault(SupportTicketStatus.WaitingForAtria) + counts.GetValueOrDefault(SupportTicketStatus.WaitingForCustomer);
        if (openCount >= SupportRules.MaxOpenTickets)
        {
            return BaseResult<SupportTicketCreatedResult>.Conflict(
                $"Şirketinizin {SupportRules.MaxOpenTickets} açık talebi var. Yeni talep açmak için önce çözülenleri kapatın.");
        }

        DateTime now = DateTime.UtcNow;
        var ticket = new SupportTicket
        {
            CompanyId = currentUser.CompanyId,
            OpenedById = user.Id,
            OpenedByName = user.FullName,
            OpenedByRole = isManager ? RoleNames.Manager : RoleNames.HumanResources,
            Topic = request.Topic,
            Priority = request.Priority ?? SupportPriority.Normal,
            Title = request.Title.Trim(),
            Device = request.IncludeDevice ? requestContext.Device : null,
            CreatedAt = now
        };
        SupportTicketFlow.CustomerWrote(ticket, now);

        string? fileError = await ticketWriter.SaveMessageAsync(
            ticket, SupportMessageKind.Customer, user, request.Description, request.Attachments, now, isNew: true, cancellationToken);
        if (fileError is not null)
        {
            return BaseResult<SupportTicketCreatedResult>.Fail("Attachments", fileError, ErrorType.Validation);
        }

        // Numara kaydedilince dolar
        return BaseResult<SupportTicketCreatedResult>.Success(
            new SupportTicketCreatedResult(ticket.Id, SupportTexts.Number(ticket.Number, ticket.CreatedAt)));
    }
}