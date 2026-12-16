using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Kişinin bir iş gününün özeti (raporların okuduğu tablo). Gece işi (ActivitySummaryJob) ham aktiflik kayıtlarından
// üretir; sadece o gün mesai içinde çevrimiçi olan kişiye satır yazılır, hiç girmeyen raporda 0 görünür.
// Sadece mesai saatleri ve çalışma günleri sayılır; tatil ve tam gün izin günlerinde satır yoktur.
// Toplantı sayısı, görevler ve izinler burada tutulmaz: raporda kendi tablolarından okunur.
// Süreler saniye. Şirketin ayarı kadar (varsayılan 24 ay) tutulur, sonra gerçekten silinir (KVKK).
public class ActivityDailySummary : CompanyEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DateOnly Date { get; set; }             // Türkiye takvimine göre gün

    public int PlannedWorkSeconds { get; set; }    // O günün mesai süresi (arife ve yarım gün izin düşülmüş)
    public int OnlineSeconds { get; set; }         // Ana ölçü: mesai içinde Atria açık (aktif + uzakta)
    public int ActiveSeconds { get; set; }         // Toplantı ve görüşme süresi dahil
    public int AwaySeconds { get; set; }           // Toplantı ve görüşmedeki uzakta süre buraya DEĞİL aktife sayılır
    public int MeetingSeconds { get; set; }
    public int CallSeconds { get; set; }

    public DateTime? FirstOnlineAt { get; set; }   // Mesai içinde ilk çevrimiçi anı (UTC)
    public DateTime? LastOnlineAt { get; set; }    // Mesai içinde son çevrimiçi anı (UTC)

    // Saat saat çevrimiçi dakika (Türkiye saati; 24 eleman, [9] = 09:00-10:00). Sadece mesai içi, öğle arası hariç.
    // Şirket raporundaki "Ofis doluluğu" ısı haritası bundan çıkar. Eski satırlarda boş dizi (0 sayılır).
    public int[] HourlyOnlineMinutes { get; set; } = [];
}