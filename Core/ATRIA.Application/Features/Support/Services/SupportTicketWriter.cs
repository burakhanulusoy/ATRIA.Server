using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Services;

// Talebe mesaj ya da iç not ekleyen tek yer: dosyaları hazırlar, metni şifreler, taleple birlikte kaydeder.
// Durumu çağıran değiştirir (SupportTicketFlow); mesaj ve yeni durum AYNI kayıtta yazılır.
public class SupportTicketWriter(
    ISupportTicketStore ticketStore,
    SupportAttachmentService attachmentService,
    IMessageEncryptor encryptor,
    IUnitOfWork unitOfWork)
{
    // Dosyalardan biri geçersizse hiçbir şey kaydedilmez ve hata metni döner; her şey yolundaysa null.
    // isNew: talep de bu kayıtta eklenir.
    public async Task<string?> SaveMessageAsync(
        SupportTicket ticket,
        SupportMessageKind kind,
        AppUser author,
        string? content,
        IReadOnlyList<AttachmentInput>? files,
        DateTime nowUtc,
        bool isNew,
        CancellationToken cancellationToken)
    {
        var (attachments, error) = await attachmentService.PrepareAsync(files, author.Id, ticket.Id, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        string text = content?.Trim() ?? string.Empty;
        bool isCustomer = kind == SupportMessageKind.Customer;

        if (isNew)
        {
            ticketStore.Add(ticket);
        }

        ticketStore.AddMessage(new SupportMessage
        {
            TicketId = ticket.Id,
            Kind = kind,
            AuthorId = author.Id,
            AuthorName = isCustomer ? author.FullName : SupportRules.AtriaName,
            AuthorTitle = isCustomer ? author.Title : null,
            EncryptedContent = text.Length == 0 ? string.Empty : encryptor.Encrypt(text, ticket.Id),
            SentAt = nowUtc,
            Attachments = attachments
        });

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await attachmentService.DeleteAsync(attachments);
            throw;
        }

        return null;
    }
}