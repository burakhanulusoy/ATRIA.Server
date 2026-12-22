using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// "Destek" sayfası: müdür şirketin bütün taleplerini, İK kendi açtıklarını görür
public class GetSupportTicketsHandler(
    ISupportTicketStore ticketStore,
    ICurrentUserService currentUser) : IRequestHandler<GetSupportTicketsQuery, BaseResult<SupportTicketListResult>>
{
    public async Task<BaseResult<SupportTicketListResult>> Handle(GetSupportTicketsQuery request, CancellationToken cancellationToken)
    {
        SupportScope scope = SupportAccess.ScopeFor(currentUser);
        int page = Math.Max(request.Page ?? 1, 1);

        var (rows, totalCount) = await ticketStore.GetPageAsync(
            scope, SupportFilterBuilder.Build(request.Filter, request.Search), page, SupportRules.PageSize, cancellationToken);
        IReadOnlyDictionary<SupportTicketStatus, int> counts = await ticketStore.GetStatusCountsAsync(scope, cancellationToken);

        DateTime now = DateTime.UtcNow;

        return BaseResult<SupportTicketListResult>.Success(new SupportTicketListResult
        {
            TotalCount = counts.Values.Sum(),
            OpenCount = counts.GetValueOrDefault(SupportTicketStatus.WaitingForAtria) + counts.GetValueOrDefault(SupportTicketStatus.WaitingForCustomer),
            ResolvedCount = counts.GetValueOrDefault(SupportTicketStatus.Resolved) + counts.GetValueOrDefault(SupportTicketStatus.Closed),
            Tickets = new PagedResult<SupportTicketItemResult>
            {
                Items = rows.Select(row => ToItem(row, now)).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = SupportRules.PageSize
            }
        });
    }

    private SupportTicketItemResult ToItem(SupportTicketRow row, DateTime now)
    {
        var item = new SupportTicketItemResult();
        SupportItemMapper.Fill(item, row, SupportTexts.ForCustomer, now);
        item.HasUnreadReply = row.HasUnreadReply && row.OpenedById == currentUser.UserId;
        return item;
    }
}