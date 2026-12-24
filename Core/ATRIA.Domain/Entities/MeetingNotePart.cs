using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Not alınan toplantıda bir kişinin bir seferde söyledikleri. SES SAKLANMAZ, burada sadece yazısı durur (şifreli).
// Özet çıkınca, çıkmazsa en geç 24 saatte GERÇEKTEN silinir. Hiçbir ekranda ve hiçbir cevapta görünmez.
public class MeetingNotePart : CompanyEntity
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }

    // Tarayıcının verdiği numara: aynı parça iki kez gelirse bir kez işlenir
    public Guid PartId { get; set; }

    public DateTime SpokenAt { get; set; }        // Konuşmanın başladığı an (UTC)
    public decimal Seconds { get; set; }

    public MeetingNotePartStatus Status { get; set; }
    public DateTime AttemptedAt { get; set; }     // Yazıya çevirmenin son denendiği an

    public string? Text { get; set; }             // Şifreli. Bitmiş parçada boşsa konuşma duyulmamıştır (gürültü, öksürük).
    public bool IsUnclear { get; set; }           // Ses bozuktu: özete girmez
}