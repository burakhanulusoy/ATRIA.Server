using ATRIA.Application.Constants;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Veritabanındaki kaydı ekrandaki haline çevirir: kayıt numarası, katalogdaki başlık, rolün Türkçe adı.
// AutoMapper değil: başlık ve numara hesaplanıyor, elle yazmak daha açık.
public static class AuditLogItemMapper
{
    public static AuditLogItemResult ToResult(AuditLog log)
    {
        return new AuditLogItemResult
        {
            Id = log.Id,
            Number = FormatNumber(log),
            OccurredAt = log.OccurredAt,
            EventCode = log.EventCode,
            Title = AuditEvents.Find(log.EventCode)?.Title ?? log.EventCode,   // Katalogdan kalkmış eski bir kod: kodun kendisi
            Category = log.Category,
            Severity = log.Severity,
            ActorKind = log.ActorKind,
            ActorUserId = log.ActorUserId,
            ActorName = log.ActorName,
            ActorRoleName = DisplayNames.ForRole(log.ActorRole),
            TargetType = log.TargetType,
            TargetId = log.TargetId,
            TargetName = log.TargetName,
            TargetDetail = log.TargetDetail,
            Summary = log.Summary,
            Changes = log.Changes,
            Details = log.Details,
            IpAddress = IpAddressDisplay.Format(log.IpAddress),
            Device = log.Device
        };
    }

    // "K-2026-018452": yıl Türkiye saatine göre, numara en az 6 hane
    public static string FormatNumber(AuditLog log)
    {
        int year = AppTimeZone.ToTurkeyTime(log.OccurredAt).Year;
        return $"K-{year}-{log.Number:D6}";
    }
}