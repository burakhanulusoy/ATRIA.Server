using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Kişinin bir günde Asistan'a yazarak sorduğu soru sayısı (kişi ve gün başına tek satır). Ne sorduğu burada YOK.
// Mesajlardan sayılmaz: "Sohbeti temizle" deyince hak yenilenmesin.
public class AssistantDailyUsage : CompanyEntity
{
    public Guid UserId { get; set; }

    public DateOnly Day { get; set; }   // Türkiye günü

    public int QuestionCount { get; set; }
}