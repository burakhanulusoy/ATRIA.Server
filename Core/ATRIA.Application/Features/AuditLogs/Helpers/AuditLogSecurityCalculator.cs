using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using System.Net;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Güvenlik bölümünün hesapları. Veritabanına dokunmaz: handler Güvenlik kategorisindeki kayıtları ve
// ilk 5 adresin son başarılı giriş zamanını okur, hesap burada.
public static class AuditLogSecurityCalculator
{
    public const int TopIpLimit = 5;
    private const int HoursInDay = 24;

    // Başarısız girişlerin en çok geldiği ilk 5 adres (handler bunlar için son başarılı girişi sorar)
    public static List<IPAddress> FindTopIps(IEnumerable<AuditLogStatRow> rows)
    {
        return GroupFailuresByIp(rows)
            .Take(TopIpLimit)
            .Select(g => g.IpAddress)
            .ToList();
    }

    // rows: dönemin Güvenlik kayıtları (başarılı girişler hariç). lastSuccessByIp: ilk 5 adresin dönemdeki son başarılı girişi.
    public static AuditLogSecurityResult Build(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AuditLogStatRow> rows,
        IReadOnlyDictionary<IPAddress, DateTime> lastSuccessByIp)
    {
        List<AuditLogStatRow> failures = rows.Where(r => r.EventCode == AuditEvents.LoginFailed.Code).ToList();
        List<IpFailures> ipGroups = GroupFailuresByIp(failures);
        List<IpFailures> otherIps = ipGroups.Skip(TopIpLimit).ToList();

        var result = new AuditLogSecurityResult
        {
            From = from,
            To = to,
            ForbiddenCount = rows.Count(r => r.EventCode == AuditEvents.Forbidden.Code),
            PasswordChangeCount = rows.Count(r => r.EventCode == AuditEvents.PasswordChanged.Code),
            EmailChangeCount = rows.Count(r => r.EventCode == AuditEvents.EmailChanged.Code),
            PhoneChangeCount = rows.Count(r => r.EventCode == AuditEvents.PhoneChanged.Code),
            FailedLoginCount = failures.Count,
            FailedLoginsByHour = CountByTurkeyHour(failures),
            TopIps = ipGroups.Take(TopIpLimit).Select(g => ToIpResult(g, rows, lastSuccessByIp)).ToList(),
            OtherIpCount = otherIps.Count,
            OtherAttemptCount = otherIps.Sum(g => g.Attempts.Count)
        };

        result.AccountChangeCount = result.PasswordChangeCount + result.EmailChangeCount + result.PhoneChangeCount;
        FillRateLimited(result, rows);

        return result;
    }

    // Adres başına başarısız girişler; çok denemeden aza, eşitse en son deneneni önce
    private static List<IpFailures> GroupFailuresByIp(IEnumerable<AuditLogStatRow> rows)
    {
        return rows
            .Where(r => r.EventCode == AuditEvents.LoginFailed.Code && r.IpAddress is not null)
            .GroupBy(r => r.IpAddress!)
            .Select(g => new IpFailures(g.Key, g.ToList()))
            .OrderByDescending(g => g.Attempts.Count)
            .ThenByDescending(g => g.Attempts.Max(r => r.OccurredAt))
            .ToList();
    }

    // 24 dilim, Türkiye saati (0 = 00:00-01:00)
    private static List<int> CountByTurkeyHour(IEnumerable<AuditLogStatRow> failures)
    {
        var counts = new int[HoursInDay];
        foreach (AuditLogStatRow failure in failures)
        {
            counts[AppTimeZone.ToTurkeyTime(failure.OccurredAt).Hour]++;
        }

        return counts.ToList();
    }

    private static AuditLogIpAttemptResult ToIpResult(
        IpFailures group,
        IReadOnlyList<AuditLogStatRow> rows,
        IReadOnlyDictionary<IPAddress, DateTime> lastSuccessByIp)
    {
        AuditLogStatRow lastAttempt = group.Attempts.MaxBy(r => r.OccurredAt)!;

        return new AuditLogIpAttemptResult
        {
            IpAddress = IpAddressDisplay.Format(group.IpAddress),
            IpAddressValue = group.IpAddress.ToString(),
            Device = lastAttempt.Device,
            AttemptCount = group.Attempts.Count,
            AccountCount = group.Attempts.Where(r => r.TargetId is not null).Select(r => r.TargetId).Distinct().Count(),
            LastAttemptAt = lastAttempt.OccurredAt,
            Status = GetStatus(group.IpAddress, lastAttempt.OccurredAt, rows, lastSuccessByIp)
        };
    }

    // Öncelik: istek sınırı > hesap kilitlendi > son denemeden sonra başarılı giriş > hiçbiri
    private static AuditIpStatus GetStatus(
        IPAddress ipAddress,
        DateTime lastAttemptAt,
        IReadOnlyList<AuditLogStatRow> rows,
        IReadOnlyDictionary<IPAddress, DateTime> lastSuccessByIp)
    {
        if (rows.Any(r => r.EventCode == AuditEvents.RateLimited.Code && ipAddress.Equals(r.IpAddress)))
        {
            return AuditIpStatus.RateLimited;
        }

        if (rows.Any(r => r.EventCode == AuditEvents.AccountLocked.Code && ipAddress.Equals(r.IpAddress)))
        {
            return AuditIpStatus.AccountLocked;
        }

        if (lastSuccessByIp.TryGetValue(ipAddress, out DateTime lastSuccessAt) && lastSuccessAt > lastAttemptAt)
        {
            return AuditIpStatus.LaterSucceeded;
        }

        return AuditIpStatus.None;
    }

    // İstek sınırı: sayı, kaç farklı adres ve en çok takılan adres
    private static void FillRateLimited(AuditLogSecurityResult result, IEnumerable<AuditLogStatRow> rows)
    {
        List<IGrouping<IPAddress, AuditLogStatRow>> byIp = rows
            .Where(r => r.EventCode == AuditEvents.RateLimited.Code && r.IpAddress is not null)
            .GroupBy(r => r.IpAddress!)
            .OrderByDescending(g => g.Count())
            .ToList();

        result.RateLimitedCount = rows.Count(r => r.EventCode == AuditEvents.RateLimited.Code);
        result.RateLimitedIpCount = byIp.Count;
        if (byIp.Count > 0)
        {
            result.RateLimitedTopIpAddress = IpAddressDisplay.Format(byIp[0].Key);
        }
    }

    private sealed record IpFailures(IPAddress IpAddress, List<AuditLogStatRow> Attempts);
}