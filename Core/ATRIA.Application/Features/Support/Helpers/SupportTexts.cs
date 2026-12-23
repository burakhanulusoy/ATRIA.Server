using ATRIA.Application.Constants;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Support.Helpers;

// Destek ekranlarının Türkçe metinleri. Durumun adı bakana göre değişir: "Atria cevaplayacak" / "Cevap bekliyor".
public static class SupportTexts
{
    public const string TicketNotFound = "Destek talebi bulunamadı.";
    public const string TicketClosed = "Bu talep kapandı, artık yazılamaz. Sorun sürüyorsa yeni bir talep açın.";
    public const string AlreadyResolved = "Bu talep zaten çözüldü.";

    public static string ForTopic(SupportTopic topic)
    {
        return topic switch
        {
            SupportTopic.TechnicalProblem => "Teknik sorun",
            SupportTopic.HowTo => "Nasıl yapılır",
            SupportTopic.Subscription => "Abonelik",
            SupportTopic.Security => "Güvenlik",
            SupportTopic.LoginProblem => "Giriş yapamayan",
            _ => "Öneri ve diğer"
        };
    }

    public static string ForCustomer(SupportTicketStatus status)
    {
        return status switch
        {
            SupportTicketStatus.WaitingForAtria => "Atria cevaplayacak",
            SupportTicketStatus.WaitingForCustomer => "Cevabınız bekleniyor",
            SupportTicketStatus.Resolved => "Çözüldü",
            _ => "Kapandı"
        };
    }

    public static string ForOwner(SupportTicketStatus status)
    {
        return status switch
        {
            SupportTicketStatus.WaitingForAtria => "Cevap bekliyor",
            SupportTicketStatus.WaitingForCustomer => "Müşteri bekleniyor",
            SupportTicketStatus.Resolved => "Çözüldü",
            _ => "Kapandı"
        };
    }

    // "D-2026-000148": yıl açıldığı yıl (Türkiye), numara bütün Atria'da tek
    public static string Number(long number, DateTime createdAt)
    {
        return $"D-{AppTimeZone.ToTurkeyTime(createdAt).Year}-{number:D6}";
    }
}