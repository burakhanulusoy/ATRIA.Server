using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Giriş yapamayan kişinin talebi. Yazdığı hiçbir şey doğrulanmamıştır:
//   - Şirket kodu yanlışsa da cevap AYNIDIR (kod deneyerek Atria'nın müşterileri bulunamasın).
//   - Talebi sadece uygulama sahibi görür (AppDbContext filtresi: OpenedById boş olan talep şirkete gösterilmez).
//   - Kişiye onay e-postası gitmez: form, başkasının adresine e-posta attırmak için kullanılamasın.
// Bot doğrulaması ve IP sınırı uçta (SupportEndpoints).
public class CreateGuestTicketHandler(
    IRepository<Company> companyRepository,
    ISupportTicketStore ticketStore,
    SupportTicketWriter ticketWriter,
    SupportNotificationService notificationService) : IRequestHandler<CreateGuestTicketCommand, BaseResult<SupportGuestCreatedResult>>
{
    public async Task<BaseResult<SupportGuestCreatedResult>> Handle(CreateGuestTicketCommand request, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        string email = request.Email.Trim().ToLowerInvariant();

        int recentCount = await ticketStore.CountGuestTicketsSinceAsync(email, now.AddDays(-1), cancellationToken);
        if (recentCount >= SupportRules.MaxGuestTicketsPerDay)
        {
            return BaseResult<SupportGuestCreatedResult>.Conflict(
                $"Bu e-posta adresiyle son 24 saatte {SupportRules.MaxGuestTicketsPerDay} talep gönderildi. Cevabımızı bekleyin ya da yarın tekrar deneyin.");
        }

        string? companyCode = string.IsNullOrWhiteSpace(request.CompanyCode) ? null : request.CompanyCode.Trim().ToUpperInvariant();
        Company? company = companyCode is null ? null : await companyRepository.GetFirstAsync(c => c.Code == companyCode);

        string fullName = request.FullName.Trim();
        var ticket = new SupportTicket
        {
            CompanyId = company?.Id,
            OpenedByName = fullName,
            ContactEmail = email,
            ContactCompanyCode = companyCode,
            Topic = SupportTopic.LoginProblem,
            Priority = SupportPriority.Normal,
            Title = $"Giriş yapamıyor: {fullName}",
            CreatedAt = now
        };
        SupportTicketFlow.CustomerWrote(ticket, now);

        await ticketWriter.SaveGuestMessageAsync(ticket, request.Message, now, cancellationToken);
        await notificationService.CustomerWroteAsync(ticket, isNew: true, turnChanged: true, cancellationToken);

        return BaseResult<SupportGuestCreatedResult>.Success(
            new SupportGuestCreatedResult(SupportTexts.Number(ticket.Number, ticket.CreatedAt), ContactMask.Email(email)));
    }
}