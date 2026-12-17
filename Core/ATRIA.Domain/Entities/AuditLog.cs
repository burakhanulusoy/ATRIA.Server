using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Domain.Entities;

// İşlem kaydı: kim, ne zaman, nereden, neyi yaptı. DEĞİŞMEZ: sadece eklenir; düzenlenmez, silinmez
// (saklama süresi dolunca gece işi gerçekten siler). Kararlar: proje notları, "İşlem kaydı kararları (17 Aralık 2026)".
//
// BaseEntity'den türemiyor: onda soft delete ve UpdatedAt var, burada ikisi de olmamalı.
// CompanyEntity'den de türemiyor: CompanyId boş olabilir (yanlış şirket koduyla giriş denemesi hiçbir şirkete ait değil).
// Bu yüzden şirket filtresi AppDbContext'te bu tablo için ayrıca veriliyor.
public class AuditLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    // Kayıt numarası: PostgreSQL'in verdiği, bütün Atria'da tek ve artan sıra. Ekranda "K-2026-018452".
    // Başka şirketlerin kayıtları da aynı sıradan numara aldığı için müdür aralarda boşluk görebilir; silme demek değildir.
    public long Number { get; set; }

    public Guid? CompanyId { get; set; }
    public DateTime OccurredAt { get; set; }   // UTC

    // İşlemi yapan, işlem ANINDAKİ haliyle (adı ya da rolü sonradan değişse bile kayıt değişmez).
    public AuditActorKind ActorKind { get; set; }
    public Guid? ActorUserId { get; set; }                  // Sistem ve oturum açmamış biri için boş
    public string ActorName { get; set; } = string.Empty;   // "Gül Kara", "Atria (otomatik)", "Oturum açılmadı"
    public string? ActorRole { get; set; }                  // Rol anahtarı ("HumanResources"); Türkçe adı okurken verilir

    // Olay: kod, kategori ve önem AuditEvents kataloğundan gelir; başlık ("Rol değiştirildi") okurken katalogdan okunur.
    public string EventCode { get; set; } = string.Empty;   // "people.work_info_changed"
    public AuditCategory Category { get; set; }
    public AuditSeverity Severity { get; set; }

    // Hedef: işlemin neye yapıldığı, işlem anındaki adıyla
    public AuditTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public string TargetName { get; set; } = string.Empty;   // "Can Öztürk", "Yazılım", "Rapor ayarları"
    public string? TargetDetail { get; set; }                 // İkinci satır: "Yazılım", "selim.erturk", "ABC Yazılım A.Ş."

    public string? Summary { get; set; }                      // Tablodaki kısa açıklama: "Ünvan, yıllık izin hakkı"
    public List<AuditLogChange> Changes { get; set; } = [];   // Önce / sonra (JSON)
    public List<AuditLogDetail> Details { get; set; } = [];   // Ek bilgiler (JSON)

    // Nereden: isteği yapanın IP adresi ve kısa cihaz bilgisi ("Chrome · Windows"). Arka plan işlerinde boş.
    public IPAddress? IpAddress { get; set; }
    public string? Device { get; set; }
}