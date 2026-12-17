using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Kartlar, grafikler ve güvenlik bölümü için bir kaydın hafif hâli (önce / sonra ve ek bilgiler okunmaz).
// Sayımlar bellekte yapılır: bir dönemde birkaç bin kayıt beklenir; büyürse sorgu tarafında gruplanır.
public record AuditLogStatRow(
    DateTime OccurredAt,
    string EventCode,
    AuditCategory Category,
    AuditSeverity Severity,
    AuditActorKind ActorKind,
    Guid? ActorUserId,
    string ActorName,
    string? ActorRole,
    Guid? TargetId,
    string TargetName,
    IPAddress? IpAddress,
    string? Device);