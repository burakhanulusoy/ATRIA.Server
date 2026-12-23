using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Services;

// Talebin ekrandaki hâli. Müşteri ve uygulama sahibi AYRI metotlardan alır: iç not, cihaz ve şirket kartı
// müşterinin cevabına hiçbir yoldan girmesin.
public class SupportTicketResultBuilder(
    ISupportTicketStore ticketStore,
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    ICompanyAdminStore companyAdminStore,
    IMessageEncryptor encryptor,
    SupportAttachmentService attachmentService)
{
    // Müdür ve İK
    public async Task<SupportTicketDetailResult> ForCustomerAsync(SupportTicket ticket, SupportScope scope, Guid? viewerId, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        var result = new SupportTicketDetailResult();
        Fill(result, ticket, SupportTexts.ForCustomer, now);
        result.HasUnreadReply = ticket.HasUnreadReply && ticket.OpenedById == viewerId;

        List<SupportMessage> messages = await ticketStore.GetMessagesAsync(ticket.Id, scope, includeNotes: false, cancellationToken);
        result.Messages = await ToMessageResultsAsync(messages, ticket.Id);
        return result;
    }

    // Uygulama sahibi: iç notlar, cihaz ve şirket kartıyla
    public async Task<SupportAdminTicketResult> ForOwnerAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        var result = new SupportAdminTicketResult
        {
            OpenedByRoleText = DisplayNames.ForRole(ticket.OpenedByRole),
            WaitingSince = ticket.WaitingSince,
            FirstReplyMinutes = ticket.FirstRepliedAt is DateTime repliedAt ? (int)Math.Round((repliedAt - ticket.CreatedAt).TotalMinutes) : null,
            Device = ticket.Device,
            Company = await BuildCompanyAsync(ticket.CompanyId, cancellationToken),
            Guest = await BuildGuestAsync(ticket, cancellationToken)
        };
        Fill(result, ticket, SupportTexts.ForOwner, now);

        List<SupportMessage> messages = await ticketStore.GetMessagesAsync(ticket.Id, SupportScope.ForOwner, includeNotes: true, cancellationToken);
        result.Messages = await ToMessageResultsAsync(messages, ticket.Id);
        return result;
    }

    private static void Fill(SupportTicketDetailResult result, SupportTicket ticket, Func<SupportTicketStatus, string> describeStatus, DateTime now)
    {
        SupportTicketStatus status = SupportTicketFlow.CurrentStatus(ticket.Status, ticket.ResolvedAt, now);

        result.Id = ticket.Id;
        result.Number = SupportTexts.Number(ticket.Number, ticket.CreatedAt);
        result.Title = ticket.Title;
        result.Topic = ticket.Topic;
        result.TopicText = SupportTexts.ForTopic(ticket.Topic);
        result.Priority = ticket.Priority;
        result.Status = status;
        result.StatusText = describeStatus(status);
        result.OpenedByName = ticket.OpenedByName;
        result.CreatedAt = ticket.CreatedAt;
        result.LastActivityAt = ticket.LastActivityAt;
        result.CanWrite = status != SupportTicketStatus.Closed;
        result.ReopensUntil = status == SupportTicketStatus.Resolved ? ticket.ResolvedAt + SupportRules.ReopenWindow : null;
    }

    private async Task<List<SupportMessageResult>> ToMessageResultsAsync(List<SupportMessage> messages, Guid ticketId)
    {
        var results = new List<SupportMessageResult>(messages.Count);
        foreach (SupportMessage message in messages)
        {
            var result = new SupportMessageResult
            {
                Id = message.Id,
                Kind = message.Kind,
                AuthorName = message.AuthorName,
                AuthorTitle = message.AuthorTitle,
                Content = message.EncryptedContent.Length == 0 ? string.Empty : encryptor.Decrypt(message.EncryptedContent, ticketId),
                SentAt = message.SentAt
            };

            foreach (SupportAttachment attachment in message.Attachments)
            {
                result.Attachments.Add(new SupportAttachmentResult(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    ChatFileTypes.IsImage(attachment.ContentType),
                    attachment.SizeInBytes,
                    await attachmentService.GetUrlAsync(attachment)));
            }

            results.Add(result);
        }

        return results;
    }

    // Giriş yapamayanın yazdığı bilgiler. "Aynı adres" sadece ipucudur, kimlik kanıtı değildir.
    private async Task<SupportGuestResult?> BuildGuestAsync(SupportTicket ticket, CancellationToken cancellationToken)
    {
        if (ticket.OpenedById is not null || ticket.ContactEmail is null)
        {
            return null;
        }

        bool? matchesManager = null;
        if (ticket.CompanyId is Guid companyId)
        {
            IReadOnlyList<UserContactRow> managers = await companyAdminStore.GetManagerContactsAsync(companyId, cancellationToken);
            matchesManager = managers.Any(m => string.Equals(m.Email, ticket.ContactEmail, StringComparison.OrdinalIgnoreCase));
        }

        return new SupportGuestResult(ticket.OpenedByName, ticket.ContactEmail, ticket.ContactCompanyCode, matchesManager);
    }

    private async Task<SupportCompanyResult?> BuildCompanyAsync(Guid? companyId, CancellationToken cancellationToken)
    {
        Company? company = companyId is Guid id ? await companyRepository.GetByIdAsync(id) : null;
        if (company is null)
        {
            return null;
        }

        return new SupportCompanyResult
        {
            Id = company.Id,
            Name = company.Name,
            Code = company.Code,
            PlanText = DisplayNames.ForSubscriptionPlan(company.Plan),
            StatusText = CompanyStateCalculator.Describe(company.Status, company.Plan, company.SubscriptionEndDate, AppTimeZone.TodayInTurkey()).Label,
            SubscriptionEndDate = company.SubscriptionEndDate,
            SeatCount = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken),
            UserLimit = company.UserLimit,
            OtherTicketCount = Math.Max(await ticketStore.CountByCompanyAsync(company.Id, cancellationToken) - 1, 0)
        };
    }
}