using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Helpers;

// Talebin durum geçişleri. Durum sadece burada değişir.
public static class SupportTicketFlow
{
    // Müşteri yazdı: sıra Atria'da. Çözülmüş talep yeniden açılır.
    // Zaten cevap bekliyorsa WaitingSince değişmez: ikinci mesaj bekleme süresini sıfırlamasın.
    public static void CustomerWrote(SupportTicket ticket, DateTime nowUtc)
    {
        if (ticket.Status != SupportTicketStatus.WaitingForAtria || ticket.WaitingSince is null)
        {
            ticket.WaitingSince = nowUtc;
        }

        ticket.Status = SupportTicketStatus.WaitingForAtria;
        ticket.ResolvedAt = null;
        ticket.LastActivityAt = nowUtc;
    }

    public static void AtriaReplied(SupportTicket ticket, DateTime nowUtc)
    {
        ticket.Status = SupportTicketStatus.WaitingForCustomer;
        ticket.WaitingSince = null;
        ticket.ResolvedAt = null;
        ticket.FirstRepliedAt ??= nowUtc;
        ticket.LastActivityAt = nowUtc;
        ticket.HasUnreadReply = ticket.OpenedById is not null;
    }

    public static void Resolve(SupportTicket ticket, DateTime nowUtc)
    {
        ticket.Status = SupportTicketStatus.Resolved;
        ticket.WaitingSince = null;
        ticket.ResolvedAt = nowUtc;
        ticket.LastActivityAt = nowUtc;
    }

    // Ekrandaki durum: 7 günü dolan çözülmüş talep, gece işi henüz çalışmamış olsa da kapanmış sayılır
    public static SupportTicketStatus CurrentStatus(SupportTicketStatus status, DateTime? resolvedAt, DateTime nowUtc)
    {
        bool isExpired = status == SupportTicketStatus.Resolved
            && resolvedAt is DateTime resolved
            && nowUtc - resolved >= SupportRules.ReopenWindow;

        return isExpired ? SupportTicketStatus.Closed : status;
    }

    public static bool IsClosed(SupportTicket ticket, DateTime nowUtc)
    {
        return CurrentStatus(ticket.Status, ticket.ResolvedAt, nowUtc) == SupportTicketStatus.Closed;
    }
}