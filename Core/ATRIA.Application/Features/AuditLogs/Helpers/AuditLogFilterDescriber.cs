using ATRIA.Application.Constants;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Excel'in 2. satırındaki ve indirme kaydındaki süzgeç açıklaması:
// "Tarih: 18.11.2026 - 17.12.2026 · Kategori: Güvenlik · Önem: Kritik · Başarılı girişler hariç"
// Dosya başkasına gönderildiğinde kayıtların TAMAMI mı, bir kısmı mı olduğu anlaşılsın.
public static class AuditLogFilterDescriber
{
    private const string UnknownPerson = "seçili kişi";

    // Kişi adları dosyadaki kayıtlardan okunur (süzgeçteki kişinin kaydı yoksa "seçili kişi")
    public static string Describe(IAuditLogFilter request, DateOnly from, DateOnly to, IReadOnlyList<AuditLog> logs)
    {
        var parts = new List<string> { $"Tarih: {from:dd.MM.yyyy} - {to:dd.MM.yyyy}" };

        if (request.Category is not null)
        {
            parts.Add($"Kategori: {DisplayNames.ForAuditCategory(request.Category.Value)}");
        }

        if (request.Severity is not null)
        {
            parts.Add($"Önem: {DisplayNames.ForAuditSeverity(request.Severity.Value)}");
        }

        if (request.ActorUserId is not null)
        {
            string name = logs.FirstOrDefault(l => l.ActorUserId == request.ActorUserId)?.ActorName ?? UnknownPerson;
            parts.Add($"İşlemi yapan: {name}");
        }

        if (request.ActorKind is not null)
        {
            parts.Add($"İşlemi yapan: {DescribeActorKind(request.ActorKind.Value)}");
        }

        if (request.TargetId is not null)
        {
            string name = logs.FirstOrDefault(l => l.TargetId == request.TargetId)?.TargetName ?? UnknownPerson;
            parts.Add($"Hedef: {name}");
        }

        if (!string.IsNullOrWhiteSpace(request.Ip))
        {
            parts.Add($"IP: {request.Ip.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            parts.Add($"Arama: \"{request.Search.Trim()}\"");
        }

        parts.Add(request.IncludeLogins == true ? "Başarılı girişler dahil" : "Başarılı girişler hariç");

        return string.Join(" · ", parts);
    }

    private static string DescribeActorKind(AuditActorKind actorKind)
    {
        switch (actorKind)
        {
            case AuditActorKind.System:
                return AuditActorNames.System;
            case AuditActorKind.Anonymous:
                return AuditActorNames.Anonymous;
            default:
                return "Kişiler";
        }
    }
}