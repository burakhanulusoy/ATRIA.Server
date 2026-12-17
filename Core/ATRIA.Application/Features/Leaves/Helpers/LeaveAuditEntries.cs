using ATRIA.Application.Constants;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Helpers;

// İzin kayıtlarının ortak biçimi: hedef İZNİN SAHİBİ ("Bu kişiyle ilgili kayıtlar" izinleri de bulsun),
// izin bilgisi hedefin ikinci satırında: "Yıllık izin · 15 Mart 2027 – 19 Mart 2027 · 5 iş günü".
// KVKK: hastalık izni özel nitelikli veri; türü yazılmaz, "Türü gizli" yazar (proje notları, 3b kararları).
public static class LeaveAuditEntries
{
    private const string HiddenType = "Türü gizli";

    public static AuditEntry Create(
        AuditEventDefinition auditEvent,
        AppUser owner,
        LeaveRequest leave,
        string? summary,
        IReadOnlyList<AuditLogDetail>? details = null,
        IReadOnlyList<AuditLogChange>? changes = null)
    {
        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Person,
            TargetId = owner.Id,
            TargetName = owner.FullName,
            TargetDetail = Describe(leave),
            Summary = summary,
            Details = details ?? Array.Empty<AuditLogDetail>(),
            Changes = changes ?? Array.Empty<AuditLogChange>()
        };
    }

    public static string Describe(LeaveRequest leave)
    {
        string dates = LeaveFormatter.FormatDates(leave.StartDate, leave.EndDate, leave.HalfDay);
        return $"{TypeName(leave.Type)} · {dates} · {LeaveFormatter.FormatDays(leave.Days)}";
    }

    private static string TypeName(LeaveType type)
    {
        if (type == LeaveType.Sick)
        {
            return HiddenType;
        }

        return DisplayNames.ForLeaveType(type);
    }
}