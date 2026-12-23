using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Queries;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Uygulama sahibinin "Destek talepleri" sayfası: kartlar ve liste. Yetki uçta (Policies.AppOwner).
public class GetSupportAdminTicketsHandler(ISupportTicketStore ticketStore)
    : IRequestHandler<GetSupportAdminTicketsQuery, BaseResult<SupportAdminListResult>>
{
    public async Task<BaseResult<SupportAdminListResult>> Handle(GetSupportAdminTicketsQuery request, CancellationToken cancellationToken)
    {
        int page = Math.Max(request.Page ?? 1, 1);

        var (rows, totalCount) = await ticketStore.GetPageAsync(
            SupportScope.ForOwner, SupportFilterBuilder.Build(request.Filter, request.Search), page, SupportRules.PageSize, cancellationToken);

        DateTime now = DateTime.UtcNow;

        return BaseResult<SupportAdminListResult>.Success(new SupportAdminListResult
        {
            Summary = await BuildSummaryAsync(cancellationToken),
            Tickets = new PagedResult<SupportAdminItemResult>
            {
                Items = rows.Select(row => ToItem(row, now)).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = SupportRules.PageSize
            }
        });
    }

    private async Task<SupportAdminSummary> BuildSummaryAsync(CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        DateTime monthStartUtc = AppTimeZone.TurkeyDayStartUtc(monthStart);
        DateTime previousStartUtc = AppTimeZone.TurkeyDayStartUtc(monthStart.AddMonths(-1));

        IReadOnlyDictionary<SupportTicketStatus, int> counts = await ticketStore.GetStatusCountsAsync(SupportScope.ForOwner, cancellationToken);
        List<SupportTimingRow> timings = await ticketStore.GetTimingsSinceAsync(previousStartUtc, cancellationToken);
        List<SupportTimingRow> thisMonth = timings.Where(t => t.CreatedAt >= monthStartUtc).ToList();

        return new SupportAdminSummary
        {
            WaitingForAtriaCount = counts.GetValueOrDefault(SupportTicketStatus.WaitingForAtria),
            WaitingForCustomerCount = counts.GetValueOrDefault(SupportTicketStatus.WaitingForCustomer),
            ResolvedCount = counts.GetValueOrDefault(SupportTicketStatus.Resolved) + counts.GetValueOrDefault(SupportTicketStatus.Closed),
            UrgentCount = await ticketStore.CountUrgentWaitingAsync(cancellationToken),
            OldestWaitingSince = await ticketStore.GetOldestWaitingSinceAsync(cancellationToken),
            OpenedThisMonth = thisMonth.Count,
            ResolvedOfThisMonth = thisMonth.Count(t => t.Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed),
            AverageFirstReplyMinutes = AverageReplyMinutes(thisMonth),
            PreviousAverageFirstReplyMinutes = AverageReplyMinutes(timings.Where(t => t.CreatedAt < monthStartUtc))
        };
    }

    // Açılıştan ilk cevaba kadar, gece ve hafta sonu dahil. Cevaplanmamış talepler hesaba girmez.
    private static int? AverageReplyMinutes(IEnumerable<SupportTimingRow> timings)
    {
        List<double> minutes = timings
            .Where(t => t.FirstRepliedAt is not null)
            .Select(t => (t.FirstRepliedAt!.Value - t.CreatedAt).TotalMinutes)
            .ToList();

        return minutes.Count == 0 ? null : (int)Math.Round(minutes.Average());
    }

    private static SupportAdminItemResult ToItem(SupportTicketRow row, DateTime now)
    {
        var item = new SupportAdminItemResult
        {
            CompanyId = row.CompanyId,
            CompanyName = row.CompanyName,
            OpenedByRoleText = DisplayNames.ForRole(row.OpenedByRole),
            IsVerified = row.OpenedById is not null,
            WaitingSince = row.WaitingSince
        };
        SupportItemMapper.Fill(item, row, SupportTexts.ForOwner, now);
        return item;
    }
}