using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using System.Net;

namespace ATRIA.Application.Features.SecurityMonitoring.Helpers;

// Kritik kayıtları olaylara toplar: süren bir saldırı 5 dakikada bir uyarı yazar, ekranda TEK kart olmalı.
// Aynı tür, aynı adres (ve giriş saldırısı dışında aynı şirket) ve aralarında 30 dakikadan az boşluk → aynı olay.
public static class SecurityAttackGrouper
{
    // En yeni olay önce
    public static List<SecurityAttack> Group(IEnumerable<SecurityCriticalRow> rows)
    {
        var attacks = new List<SecurityAttack>();

        foreach (var group in rows.GroupBy(ToKey))
        {
            SecurityAttack? current = null;
            foreach (SecurityCriticalRow row in group.OrderBy(r => r.OccurredAt))
            {
                if (current is not null && row.OccurredAt - current.LastAt <= SecurityRules.AttackGap)
                {
                    current = current with { LastAt = row.OccurredAt };
                    attacks[^1] = current;
                    continue;
                }

                current = new SecurityAttack(group.Key.Kind, group.Key.IpAddress, group.Key.CompanyId, row.OccurredAt, row.OccurredAt);
                attacks.Add(current);
            }
        }

        return attacks.OrderByDescending(a => a.LastAt).ToList();
    }

    private static (SecurityAttentionKind Kind, IPAddress? IpAddress, Guid? CompanyId) ToKey(SecurityCriticalRow row)
    {
        SecurityAttentionKind kind = SecurityRules.KindOf(row.EventCode);

        // Hesabını güvenliğe alan kişinin KENDİ adresi saldırgan gibi görünmesin
        IPAddress? ipAddress = kind == SecurityAttentionKind.AccountSecured ? null : row.IpAddress;

        // Giriş ve SMS saldırısı birçok şirkete birden olabilir: kayıttaki şirket sadece son denenendir
        bool hasCompany = kind is not (SecurityAttentionKind.LoginAttack or SecurityAttentionKind.SmsAbuse);

        return (kind, ipAddress, hasCompany ? row.CompanyId : null);
    }
}

// FirstAt, LastAt: ilk ve son uyarının zamanı
public record SecurityAttack(SecurityAttentionKind Kind, IPAddress? IpAddress, Guid? CompanyId, DateTime FirstAt, DateTime LastAt);