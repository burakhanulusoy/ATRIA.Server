using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Helpers;

// Liste satırının iki tarafta ortak alanları
public static class SupportItemMapper
{
    public static void Fill(SupportTicketItemResult item, SupportTicketRow row, Func<SupportTicketStatus, string> describeStatus, DateTime nowUtc)
    {
        SupportTicketStatus status = SupportTicketFlow.CurrentStatus(row.Status, row.ResolvedAt, nowUtc);

        item.Id = row.Id;
        item.Number = SupportTexts.Number(row.Number, row.CreatedAt);
        item.Title = row.Title;
        item.Topic = row.Topic;
        item.TopicText = SupportTexts.ForTopic(row.Topic);
        item.Priority = row.Priority;
        item.Status = status;
        item.StatusText = describeStatus(status);
        item.OpenedByName = row.OpenedByName;
        item.CreatedAt = row.CreatedAt;
        item.LastActivityAt = row.LastActivityAt;
    }
}