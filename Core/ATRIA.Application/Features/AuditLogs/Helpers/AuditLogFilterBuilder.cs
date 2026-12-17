using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Domain.Constants;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Ekrandan gelen süzgeci sorgu süzgecine çevirir: tarihler UTC'ye, IP adrese, arama metni başlık kodlarına ve kayıt numarasına.
// Liste ve Excel (4c) aynı sonucu versin diye tek yerde.
public static partial class AuditLogFilterBuilder
{
    private static readonly CompareInfo TurkishCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public static AuditLogQueryFilter Build(IAuditLogFilter request, DateOnly today)
    {
        var (from, to) = AuditLogPeriod.Resolve(request.From, request.To, today);
        string? search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();

        return new AuditLogQueryFilter(
            AppTimeZone.TurkeyDayStartUtc(from),
            AppTimeZone.TurkeyDayStartUtc(to.AddDays(1)),
            request.Category,
            request.Severity,
            request.ActorUserId,
            request.ActorKind,
            request.TargetId,
            ParseIp(request.Ip),
            search,
            FindEventCodes(search),
            ParseNumber(search),
            request.IncludeLogins ?? false);
    }

    // Doğrulayıcı kullanır: boş ya da geçerli bir IPv4 / IPv6 adresi
    public static bool IsValidIp(string? ip)
    {
        return string.IsNullOrWhiteSpace(ip) || IPAddress.TryParse(ip.Trim(), out _);
    }

    private static IPAddress? ParseIp(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return null;
        }

        return IPAddress.Parse(ip.Trim());
    }

    // Başlık veritabanında değil katalogda: "onay" yazılınca "İzin onaylandı" olayının kodu aramaya eklenir.
    // Türkçe büyük-küçük harf kuralıyla ("İZİN" ile "izin" aynı).
    private static List<string> FindEventCodes(string? search)
    {
        if (search is null)
        {
            return [];
        }

        return AuditEvents.All
            .Where(e => TurkishCompare.IndexOf(e.Title, search, CompareOptions.IgnoreCase) >= 0)
            .Select(e => e.Code)
            .ToList();
    }

    // "K-2026-018452" ya da "18452": kayıt numarası (yıl kısmı numarayı değiştirmez, numara bütün Atria'da tek)
    private static long? ParseNumber(string? search)
    {
        if (search is null)
        {
            return null;
        }

        Match match = RecordNumberPattern().Match(search);
        if (!match.Success)
        {
            return null;
        }

        if (long.TryParse(match.Groups[1].Value, out long number))
        {
            return number;
        }

        return null;
    }

    [GeneratedRegex(@"^(?:K-\d{4}-)?(\d{1,18})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RecordNumberPattern();
}