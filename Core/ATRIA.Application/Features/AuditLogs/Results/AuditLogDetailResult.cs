using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Results;

// Bir işlem kaydının ayrıntısı (ekrandaki sağ panel): önce / sonra değerleri, ek bilgiler, IP ve cihaz.
public class AuditLogDetailResult
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;        // "K-2026-018452"
    public DateTime OccurredAt { get; set; }                   // UTC (Angular "17 Aralık 2026 Perşembe, 09:42:18" yazar)

    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public AuditCategory Category { get; set; }
    public AuditSeverity Severity { get; set; }
    public string? Rule { get; set; }                         // Kritik güvenlik olaylarında "Kural:" satırı; diğerlerinde boş

    public AuditActorKind ActorKind { get; set; }
    public Guid? ActorUserId { get; set; }                     // "Bu kullanıcının yaptığı işlemler" bağlantısı (actorUserId süzgeci)
    public string ActorName { get; set; } = string.Empty;
    public string ActorDetail { get; set; } = string.Empty;   // Rolün Türkçe adı, "Sistem" ya da oturumsuzda IP adresi

    public AuditTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }                        // "Bu kişiyle ilgili kayıtlar" bağlantısı (targetId süzgeci)
    public string TargetName { get; set; } = string.Empty;
    public string? TargetDetail { get; set; }

    public string? Summary { get; set; }
    public List<AuditLogChange> Changes { get; set; } = [];
    public List<AuditLogDetail> Details { get; set; } = [];

    public string IpAddress { get; set; } = string.Empty;     // Ekranda görünen: "192.0.2.14", "Yerel bilgisayar (geliştirme)", "Bilinmiyor"
    public string? IpAddressValue { get; set; }                // Adresin kendisi: "Bu IP adresinin bütün kayıtları" bağlantısı (ip süzgeci); yoksa boş
    public string? Device { get; set; }
}