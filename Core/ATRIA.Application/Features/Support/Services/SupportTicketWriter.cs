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
    // Giriş yapmış kişinin mesajı. Dosyalardan biri geçersizse hiçbir şey kaydedilmez ve Error dolar; yoksa Message dolar.
    // isNew: talep de bu kayıtta eklenir.
    public async Task<(SupportMessage? Message, string? Error)> SaveMessageAsync(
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
            return (null, error);
        }

        bool isCustomer = kind == SupportMessageKind.Customer;
        SupportMessage message = CreateMessage(ticket, kind, content, nowUtc);
        message.AuthorId = author.Id;
        message.AuthorName = isCustomer ? author.FullName : SupportRules.AtriaName;
        message.AuthorTitle = isCustomer ? author.Title : null;
        message.Attachments = attachments;

        await SaveAsync(ticket, message, isNew, cancellationToken);
        return (message, null);
    }

    // Giriş yapamayan kişinin talebi ve mesajı: hesabı yok, dosya ekleyemez
    public async Task SaveGuestMessageAsync(SupportTicket ticket, string content, DateTime nowUtc, CancellationToken cancellationToken)
    {
        SupportMessage message = CreateMessage(ticket, SupportMessageKind.Customer, content, nowUtc);
        message.AuthorName = ticket.OpenedByName;

        await SaveAsync(ticket, message, isNew: true, cancellationToken);
    }

    private SupportMessage CreateMessage(SupportTicket ticket, SupportMessageKind kind, string? content, DateTime nowUtc)
    {
        string text = content?.Trim() ?? string.Empty;

        return new SupportMessage
        {
            TicketId = ticket.Id,
            Kind = kind,
            EncryptedContent = text.Length == 0 ? string.Empty : encryptor.Encrypt(text, ticket.Id),
            SentAt = nowUtc
        };
    }

    private async Task SaveAsync(SupportTicket ticket, SupportMessage message, bool isNew, CancellationToken cancellationToken)
    {
        if (isNew)
        {
            ticketStore.Add(ticket);
        }

        ticketStore.AddMessage(message);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await attachmentService.DeleteAsync(message.Attachments);
            throw;
        }
    }
}