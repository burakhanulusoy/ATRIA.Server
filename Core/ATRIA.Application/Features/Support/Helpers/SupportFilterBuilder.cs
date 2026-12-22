using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;
using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.Support.Helpers;

// Listelerin süzgeci: durum grubu ve arama
public static partial class SupportFilterBuilder
{
    private static readonly SupportTicketStatus[] Open = [SupportTicketStatus.WaitingForAtria, SupportTicketStatus.WaitingForCustomer];
    private static readonly SupportTicketStatus[] Done = [SupportTicketStatus.Resolved, SupportTicketStatus.Closed];

    public static SupportTicketFilter Build(SupportListFilter? filter, string? search)
    {
        IReadOnlyCollection<SupportTicketStatus> statuses = filter switch
        {
            SupportListFilter.Open => Open,
            SupportListFilter.WaitingForAtria => [SupportTicketStatus.WaitingForAtria],
            SupportListFilter.WaitingForCustomer => [SupportTicketStatus.WaitingForCustomer],
            SupportListFilter.Resolved => Done,
            _ => []
        };

        string? text = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        return new SupportTicketFilter(statuses, text, ParseNumber(text));
    }

    // "D-2026-000148" ya da "148"
    private static long? ParseNumber(string? search)
    {
        if (search is null)
        {
            return null;
        }

        Match match = TicketNumberPattern().Match(search);
        return match.Success && long.TryParse(match.Groups[1].Value, out long number) ? number : null;
    }

    [GeneratedRegex(@"^(?:D-\d{4}-)?(\d{1,18})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TicketNumberPattern();
}

// Listenin üstündeki sekmeler. Resolved: çözülenler ve kapananlar birlikte.
public enum SupportListFilter
{
    All = 1,
    Open = 2,
    WaitingForAtria = 3,
    WaitingForCustomer = 4,
    Resolved = 5
}