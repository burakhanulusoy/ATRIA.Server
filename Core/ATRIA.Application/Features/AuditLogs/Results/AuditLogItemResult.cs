using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Results;

// Bir işlem kaydı, ekranda gösterilecek haliyle. Şimdilik /api/dev/audit-logs döner; 4. adımda liste ve ayrıntı da kullanacak.
public class AuditLogItemResult
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;        // "K-2026-018452"
    public DateTime OccurredAt { get; set; }                   // UTC (Angular Türkiye saatine çevirir)

    public string EventCode { get; set; } = string.Empty;     // "company.report_settings_changed"
    public string Title { get; set; } = string.Empty;         // "Rapor ayarları değişti" (katalogdan)
    public AuditCategory Category { get; set; }
    public AuditSeverity Severity { get; set; }

    public AuditActorKind ActorKind { get; set; }
    public Guid? ActorUserId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string ActorRoleName { get; set; } = string.Empty; // Türkçe: "İnsan Kaynakları" (sistem ve oturumsuzda boş)

    public AuditTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public string TargetName { get; set; } = string.Empty;
    public string? TargetDetail { get; set; }

    public string? Summary { get; set; }
    public List<AuditLogChange> Changes { get; set; } = [];
    public List<AuditLogDetail> Details { get; set; } = [];

    public string? IpAddress { get; set; }
    public string? Device { get; set; }
}