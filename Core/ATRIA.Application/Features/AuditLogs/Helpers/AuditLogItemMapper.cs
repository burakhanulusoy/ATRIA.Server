using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Veritabanındaki kaydı ekrandaki haline çevirir: kayıt numarası, katalogdaki başlık ve kural, işlemi yapanın ikinci satırı.
// AutoMapper değil: başlık, numara ve ikinci satır hesaplanıyor, elle yazmak daha açık.
public static class AuditLogItemMapper
{
    private const string SystemActorDetail = "Sistem";

    // Tablo satırı
    public static AuditLogListItemResult ToListItem(AuditLogListRow row)
    {
        return new AuditLogListItemResult
        {
            Id = row.Id,
            Number = FormatNumber(row.Number, row.OccurredAt),
            OccurredAt = row.OccurredAt,
            EventCode = row.EventCode,
            Title = GetTitle(row.EventCode),
            Category = row.Category,
            Severity = row.Severity,
            ActorKind = row.ActorKind,
            ActorUserId = row.ActorUserId,
            ActorName = row.ActorName,
            ActorDetail = DescribeActor(row.ActorKind, row.ActorRole, row.IpAddress),
            TargetType = row.TargetType,
            TargetId = row.TargetId,
            TargetName = row.TargetName,
            TargetDetail = row.TargetDetail,
            Summary = row.Summary
        };
    }

    // Ayrıntı paneli
    public static AuditLogDetailResult ToDetail(AuditLog log)
    {
        return new AuditLogDetailResult
        {
            Id = log.Id,
            Number = FormatNumber(log.Number, log.OccurredAt),
            OccurredAt = log.OccurredAt,
            EventCode = log.EventCode,
            Title = GetTitle(log.EventCode),
            Category = log.Category,
            Severity = log.Severity,
            Rule = AuditEvents.Find(log.EventCode)?.Rule,
            ActorKind = log.ActorKind,
            ActorUserId = log.ActorUserId,
            ActorName = log.ActorName,
            ActorDetail = DescribeActor(log.ActorKind, log.ActorRole, log.IpAddress),
            TargetType = log.TargetType,
            TargetId = log.TargetId,
            TargetName = log.TargetName,
            TargetDetail = log.TargetDetail,
            Summary = log.Summary,
            Changes = log.Changes,
            Details = log.Details,
            IpAddress = IpAddressDisplay.Format(log.IpAddress),
            IpAddressValue = log.IpAddress?.ToString(),
            Device = log.Device
        };
    }

    // "K-2026-018452": yıl Türkiye saatine göre, numara en az 6 hane
    public static string FormatNumber(long number, DateTime occurredAt)
    {
        int year = AppTimeZone.ToTurkeyTime(occurredAt).Year;
        return $"K-{year}-{number:D6}";
    }

    // Katalogdan kalkmış eski bir kod: kodun kendisi
    private static string GetTitle(string eventCode)
    {
        return AuditEvents.Find(eventCode)?.Title ?? eventCode;
    }

    // İşlemi yapanın ikinci satırı (tasarımdaki gibi): kişide rolü, Atria'da "Sistem", oturum açmamış birinde IP adresi
    private static string DescribeActor(AuditActorKind actorKind, string? actorRole, IPAddress? ipAddress)
    {
        switch (actorKind)
        {
            case AuditActorKind.System:
                return SystemActorDetail;
            case AuditActorKind.Anonymous:
                return IpAddressDisplay.Format(ipAddress);
            default:
                return DisplayNames.ForRole(actorRole);
        }
    }
}