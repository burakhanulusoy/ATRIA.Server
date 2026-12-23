using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Destek talebi: müdür ya da İK açar, uygulama sahibi cevaplar.
// CompanyEntity'den türemiyor: giriş yapamayanların talebinde şirket belli olmayabilir. Bu yüzden şirket filtresi
// AppDbContext'te elle verilir (işlem kaydındaki gibi). Kararlar: proje notları, "Destek talepleri kararları (22 Aralık 2026)".
public class SupportTicket
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    // PostgreSQL verir, bütün Atria'da tek ve artan sıra. Ekranda "D-2026-000148".
    public long Number { get; set; }

    public Guid? CompanyId { get; set; }

    // Açan kişi, açtığı ANDAKİ adı ve rolüyle (sonradan ayrılsa ya da rolü değişse de talep bozulmaz)
    public Guid? OpenedById { get; set; }
    public string OpenedByName { get; set; } = string.Empty;
    public string? OpenedByRole { get; set; }            // Rol anahtarı ("Manager")


    // Giriş yapamayanın formu (D2): OpenedById BOŞTUR, aşağıdakiler kişinin yazdığı ve DOĞRULANMAMIŞ bilgilerdir.
    // Bu talepleri sadece uygulama sahibi görür (AppDbContext filtresi).
    public string? ContactEmail { get; set; }            // Cevabın gideceği adres, küçük harfle
    public string? ContactCompanyCode { get; set; }      // Yazdığı şirket kodu; yanlış olabilir


    public SupportTopic Topic { get; set; }
    public SupportPriority Priority { get; set; }
    public SupportTicketStatus Status { get; set; }
    public string Title { get; set; } = string.Empty;    // ŞİFRESİZ: listede arama başlıkla yapılır
    public string? Device { get; set; }                  // "Chrome · Windows"; kişi izin verdiyse

    public DateTime CreatedAt { get; set; }              // UTC
    public DateTime LastActivityAt { get; set; }         // Son yazışma. İç not DEĞİŞTİRMEZ: müşteri not yazıldığını anlamasın
    public DateTime? WaitingSince { get; set; }          // Müşteri ne zamandır cevap bekliyor; beklemiyorsa boş
    public DateTime? FirstRepliedAt { get; set; }        // İlk cevap (ortalama ilk cevap süresi)
    public DateTime? ResolvedAt { get; set; }

    public bool HasUnreadReply { get; set; }             // Açan kişi son cevabı henüz okumadı (listedeki mavi nokta)
}