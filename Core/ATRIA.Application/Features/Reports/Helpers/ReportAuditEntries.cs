using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Helpers;

// Rapor görüntüleme ve indirme kayıtlarının ortak biçimi (proje notları, 3c kararları).
// Tek kişilik raporda hedef o kişi; şirket raporu ve toplu defterde hedef raporun kendisi, kapsam ayrıntıda.
public static class ReportAuditEntries
{
    // Kişi raporu (ekran ya da PDF): hedef kişi, özet dönem
    public static AuditEntry ForPerson(AuditEventDefinition auditEvent, Guid userId, string fullName, string? departmentName, DateOnly from, DateOnly to)
    {
        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Person,
            TargetId = userId,
            TargetName = fullName,
            TargetDetail = departmentName,
            Summary = AuditValueFormat.Period(from, to)
        };
    }

    // Şirket raporu (PDF ya da Excel): hedef "Şirket raporu", ikinci satırda kapsam ("Tüm şirket" ya da departman)
    public static AuditEntry ForCompany(AuditEventDefinition auditEvent, string scopeName, DateOnly from, DateOnly to)
    {
        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Report,
            TargetName = "Şirket raporu",
            TargetDetail = scopeName,
            Summary = AuditValueFormat.Period(from, to),
            Details =
            [
                new AuditLogDetail { Label = "Kapsam", Value = scopeName },
                new AuditLogDetail { Label = "Dönem", Value = AuditValueFormat.Period(from, to) }
            ]
        };
    }

    // İzin defteri: tek kişiyse hedef o kişi, toplu ise "İzin defteri" ve kapsam. Özet: "PDF · 2026"
    public static AuditEntry ForLeaveLedger(IReadOnlyList<LedgerPersonRow> people, string scopeName, bool isSinglePerson, int year, string format)
    {
        var details = new List<AuditLogDetail>
        {
            new() { Label = "Yıl", Value = year.ToString() },
            new() { Label = "Kapsam", Value = scopeName },
            new() { Label = "Kişi sayısı", Value = people.Count.ToString() },
            new() { Label = "Biçim", Value = format }
        };

        if (isSinglePerson && people.Count == 1)
        {
            LedgerPersonRow person = people[0];
            return new AuditEntry
            {
                Event = AuditEvents.LeaveLedgerDownloaded,
                TargetType = AuditTargetType.Person,
                TargetId = person.UserId,
                TargetName = person.FullName,
                TargetDetail = person.DepartmentName,
                Summary = $"{format} · {year}",
                Details = details
            };
        }

        return new AuditEntry
        {
            Event = AuditEvents.LeaveLedgerDownloaded,
            TargetType = AuditTargetType.Report,
            TargetName = "İzin defteri",
            TargetDetail = scopeName,
            Summary = $"{format} · {year}",
            Details = details
        };
    }
}