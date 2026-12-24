using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Bir şirketin yapay zekâ ayarı (şirket başına tek satır). Satır yoksa şirkette yapay zekâ hiç açılmamıştır.
// CompanyEntity'den türemiyor: uygulama sahibinin şirketi yok, şirket filtresi ona hiçbir satır göstermezdi.
// Bu yüzden şirket koşulu her sorguda ELLE yazılır (CompanyAiAccess). Müdürün kararı ayrı tabloda: AiConsent.
public class CompanyAiSetting : BaseEntity
{
    public Guid CompanyId { get; set; }

    public DateTime? EnabledAt { get; set; }                // Uygulama sahibi açtı (UTC); boşsa kapalı
    public DateTime? PausedAt { get; set; }                 // Uygulama sahibi durdurdu
    public decimal? CustomMonthlyLimitUsd { get; set; }     // Boşsa paketin sınırı

    public int? CustomDailyQuestionLimit { get; set; }      // Kişi başı günlük soru; boşsa ortak sayı

    // Müdür ek kullanım istedi: ek hak verilince boşalır
    public DateTime? ExtraRequestedAt { get; set; }
    public Guid? ExtraRequestTicketId { get; set; }         // Destek talebi
}