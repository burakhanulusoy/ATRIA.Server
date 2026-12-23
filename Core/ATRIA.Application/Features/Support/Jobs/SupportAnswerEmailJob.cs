using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ATRIA.Application.Features.Support.Jobs;

// Giriş yapamayan kişiye cevabın METNİNİ e-postayla gönderir (içeri girip okuyamaz). Uygulama sahibi cevaplayınca kuyruğa girer.
// Metin burada, gönderilirken çözülür. SMTP hatasında Hangfire tekrar dener.
public class SupportAnswerEmailJob(
    ISupportTicketStore ticketStore,
    IMessageEncryptor encryptor,
    IEmailService emailService,
    ILogger<SupportAnswerEmailJob> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task RunAsync(Guid messageId, CancellationToken cancellationToken)
    {
        SupportMessage? message = await ticketStore.GetMessageWithTicketAsync(messageId, cancellationToken);
        string? toEmail = message?.Ticket.ContactEmail;
        if (message is null || toEmail is null)
        {
            logger.LogWarning("Destek cevabı gönderilmedi: mesaj ya da alıcı bulunamadı. Mesaj: {MessageId}", messageId);
            return;
        }

        SupportTicket ticket = message.Ticket;
        var email = new SupportAnswerEmail(
            ToEmail: toEmail,
            ToName: ticket.OpenedByName,
            Number: SupportTexts.Number(ticket.Number, ticket.CreatedAt),
            AnsweredAtText: AppTimeZone.ToTurkeyTime(message.SentAt).ToString("d MMMM yyyy, HH:mm", Turkish),
            AnswerText: encryptor.Decrypt(message.EncryptedContent, ticket.Id));

        await emailService.SendSupportAnswerAsync(email, cancellationToken);
    }
}