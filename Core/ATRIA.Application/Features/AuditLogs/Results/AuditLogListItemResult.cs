using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Results;

// İşlem kaydı tablosunun bir satırı. Değişiklikler, ek bilgiler, IP ve cihaz ayrıntıda (GET /api/audit-logs/{id}).
public class AuditLogListItemResult
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;        // "K-2026-018452"
    public DateTime OccurredAt { get; set; }                   // UTC (Angular Türkiye saatine çevirir)

    public string EventCode { get; set; } = string.Empty;     // "people.work_info_changed" (satırın üçüncü satırı)
    public string Title { get; set; } = string.Empty;         // "İş bilgileri değiştirildi" (katalogdan)
    public AuditCategory Category { get; set; }
    public AuditSeverity Severity { get; set; }

    public AuditActorKind ActorKind { get; set; }
    public Guid? ActorUserId { get; set; }
    public string ActorName { get; set; } = string.Empty;     // "Gül Kara", "Atria (otomatik)", "Oturum açılmadı"
    public string ActorDetail { get; set; } = string.Empty;   // İkinci satır: rolün Türkçe adı, "Sistem" ya da oturumsuzda IP adresi

    public AuditTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public string TargetName { get; set; } = string.Empty;
    public string? TargetDetail { get; set; }

    public string? Summary { get; set; }                      // Başlığın altındaki kısa açıklama
}