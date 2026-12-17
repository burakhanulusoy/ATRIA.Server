using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Helpers;

// Tatil kayıtlarının ortak biçimi: hedef tatilin adı, ikinci satırda tarihi ("29 Ekim 2026", arifede "28 Ekim 2026, yarım gün").
public static class HolidayAuditEntries
{
    public static AuditEntry Create(AuditEventDefinition auditEvent, CompanyHoliday holiday, AuditChangeList? changes = null)
    {
        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Holiday,
            TargetId = holiday.Id,
            TargetName = holiday.Name,
            TargetDetail = DescribeDate(holiday),
            Summary = changes?.BuildSummary(),
            Changes = changes?.Items ?? Array.Empty<AuditLogChange>()
        };
    }

    public static string DescribeDate(CompanyHoliday holiday)
    {
        string date = AuditValueFormat.Date(holiday.Date)!;
        if (holiday.IsHalfDay)
        {
            return $"{date}, yarım gün";
        }

        return date;
    }
}