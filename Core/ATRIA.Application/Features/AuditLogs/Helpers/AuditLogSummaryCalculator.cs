using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Özet ucunun hesapları (kartlar, günlük grafik, kategori dağılımı, işlem yapanlar, uyarı bandı).
// Veritabanına dokunmaz: handler kayıtları okur, hesap burada (xUnit ile kolay denensin diye).
public static class AuditLogSummaryCalculator
{
    private const int LockedNameLimit = 5;
    private static readonly AuditCategory[] AllCategories = Enum.GetValues<AuditCategory>();

    // rows ve previousRows başarılı girişler hariç (GetStatRowsAsync); giriş sayıları ayrı gelir
    public static AuditLogSummaryResult Build(
        DateOnly from,
        DateOnly to,
        DateOnly previousFrom,
        DateOnly previousTo,
        IReadOnlyList<AuditLogStatRow> rows,
        IReadOnlyList<AuditLogStatRow> previousRows,
        int loginCount,
        int previousLoginCount,
        Func<DateOnly, bool> isWorkDay,
        IReadOnlyList<AuditLog> criticalLogs,
        Guid? currentUserId)
    {
        return new AuditLogSummaryResult
        {
            From = from,
            To = to,
            PreviousFrom = previousFrom,
            PreviousTo = previousTo,
            TotalCount = rows.Count + loginCount,
            PreviousTotalCount = previousRows.Count + previousLoginCount,
            ActionCount = rows.Count,
            PreviousActionCount = previousRows.Count,
            LoginCount = loginCount,
            CriticalCount = rows.Count(r => r.Severity == AuditSeverity.Critical),
            PreviousCriticalCount = previousRows.Count(r => r.Severity == AuditSeverity.Critical),
            FailedLoginCount = CountEvent(rows, AuditEvents.LoginFailed),
            PreviousFailedLoginCount = CountEvent(previousRows, AuditEvents.LoginFailed),
            FailedLoginTopIpCount = CountTopIpFailures(rows),
            LockedAccountCount = CountLockedAccounts(rows),
            PreviousLockedAccountCount = CountLockedAccounts(previousRows),
            LockedAccountNames = GetLockedAccountNames(rows),
            Days = BuildDays(from, to, rows, isWorkDay),
            Categories = BuildCategories(rows),
            Actors = BuildActors(rows),
            Alerts = criticalLogs.Select(log => ToAlert(log, currentUserId)).ToList()
        };
    }

    private static int CountEvent(IEnumerable<AuditLogStatRow> rows, AuditEventDefinition auditEvent)
    {
        return rows.Count(r => r.EventCode == auditEvent.Code);
    }

    // Tek bir adresten gelen en çok başarısız giriş ("31'i tek IP adresinden")
    private static int CountTopIpFailures(IEnumerable<AuditLogStatRow> rows)
    {
        List<int> counts = rows
            .Where(r => r.EventCode == AuditEvents.LoginFailed.Code && r.IpAddress is not null)
            .GroupBy(r => r.IpAddress!)
            .Select(g => g.Count())
            .ToList();

        if (counts.Count == 0)
        {
            return 0;
        }

        return counts.Max();
    }

    // Aynı hesap iki kez kilitlendiyse bir sayılır
    private static int CountLockedAccounts(IEnumerable<AuditLogStatRow> rows)
    {
        return rows
            .Where(r => r.EventCode == AuditEvents.AccountLocked.Code && r.TargetId is not null)
            .Select(r => r.TargetId)
            .Distinct()
            .Count();
    }

    // En son kilitlenenden başlayarak
    private static List<string> GetLockedAccountNames(IEnumerable<AuditLogStatRow> rows)
    {
        return rows
            .Where(r => r.EventCode == AuditEvents.AccountLocked.Code)
            .OrderByDescending(r => r.OccurredAt)
            .Select(r => r.TargetName)
            .Distinct()
            .Take(LockedNameLimit)
            .ToList();
    }

    // Dönemin her günü (kayıt olmayan günler sıfırla), gün Türkiye saatine göre
    private static List<AuditLogDayResult> BuildDays(DateOnly from, DateOnly to, IEnumerable<AuditLogStatRow> rows, Func<DateOnly, bool> isWorkDay)
    {
        Dictionary<DateOnly, List<AuditLogStatRow>> rowsByDay = rows
            .GroupBy(r => DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(r.OccurredAt)))
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = new List<AuditLogDayResult>();
        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            List<AuditLogStatRow> dayRows = new();
            if (rowsByDay.TryGetValue(date, out List<AuditLogStatRow>? found))
            {
                dayRows = found;
            }

            days.Add(new AuditLogDayResult
            {
                Date = date,
                IsWorkDay = isWorkDay(date),
                Total = dayRows.Count,
                Counts = AllCategories
                    .Select(c => new AuditLogCategoryCountResult { Category = c, Count = dayRows.Count(r => r.Category == c) })
                    .ToList()
            });
        }

        return days;
    }

    // Altı kategori her zaman; büyükten küçüğe, eşitse katalog sırasıyla
    private static List<AuditLogCategoryShareResult> BuildCategories(IReadOnlyList<AuditLogStatRow> rows)
    {
        int total = rows.Count;

        return AllCategories
            .Select(c =>
            {
                int count = rows.Count(r => r.Category == c);
                return new AuditLogCategoryShareResult { Category = c, Count = count, Percent = ToPercent(count, total) };
            })
            .OrderByDescending(share => share.Count)
            .ThenBy(share => share.Category)
            .ToList();
    }

    private static int ToPercent(int count, int total)
    {
        if (total == 0)
        {
            return 0;
        }

        return (int)Math.Round(count * 100.0 / total, MidpointRounding.AwayFromZero);
    }

    // Kişi başına (Atria ve oturum açmamış biri birer satır). Ad, kişinin en yeni kaydındaki hâli.
    private static List<AuditLogActorCountResult> BuildActors(IEnumerable<AuditLogStatRow> rows)
    {
        return rows
            .GroupBy(r => new { r.ActorKind, r.ActorUserId })
            .Select(g =>
            {
                AuditLogStatRow latest = g.MaxBy(r => r.OccurredAt)!;
                return new AuditLogActorCountResult
                {
                    ActorKind = g.Key.ActorKind,
                    ActorUserId = g.Key.ActorUserId,
                    ActorName = GetActorName(latest),
                    ActorDetail = GetActorDetail(latest),
                    Count = g.Count()
                };
            })
            .OrderByDescending(a => a.Count)
            .ThenBy(a => a.ActorName)
            .ToList();
    }

    private static string GetActorName(AuditLogStatRow row)
    {
        if (row.ActorKind == AuditActorKind.Anonymous)
        {
            return AuditActorNames.Anonymous;
        }

        return row.ActorName;
    }

    private static string GetActorDetail(AuditLogStatRow row)
    {
        switch (row.ActorKind)
        {
            case AuditActorKind.System:
                return AuditLogItemMapper.SystemActorDetail;
            case AuditActorKind.Anonymous:
                return string.Empty;
            default:
                return DisplayNames.ForRole(row.ActorRole);
        }
    }

    private static AuditLogAlertResult ToAlert(AuditLog log, Guid? currentUserId)
    {
        return new AuditLogAlertResult
        {
            Id = log.Id,
            Number = AuditLogItemMapper.FormatNumber(log.Number, log.OccurredAt),
            OccurredAt = log.OccurredAt,
            EventCode = log.EventCode,
            Title = AuditEvents.Find(log.EventCode)?.Title ?? log.EventCode,
            TargetName = log.TargetName,
            TargetDetail = log.TargetDetail,
            Summary = log.Summary,
            IpAddress = IpAddressDisplay.Format(log.IpAddress),
            IpAddressValue = log.IpAddress?.ToString(),
            Details = log.Details,
            ConcernsMe = currentUserId is not null && log.TargetId == currentUserId
        };
    }
}