using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace ATRIA.API.Security;

// Hangfire panelinin girişi (sadece uygulama sahibi). Panel tarayıcıda açılır ve JWT başlığını göremez; bu yüzden:
//   1) Uygulama sahibi POST /api/admin/hangfire-session ile 60 saniyelik, TEK kullanımlık bir bilet alır.
//   2) Tarayıcı /hangfire-login?ticket=... adresini açar; bilet doğruysa 30 dakikalık panel çerezi yazılır ve /hangfire'a gidilir.
//   3) Panel her istekte bu çerezi doğrular (HangfireDashboardAuthorizationFilter).
// Kullanılan bilet ortak bellekte işaretlenir (ISharedStore): aynı bilet ikinci kez başka bir API'de de geçmez.
// Bilet ve çerez ASP.NET Data Protection ile imzalı ve şifreli; süre içlerinde (ITimeLimitedDataProtector).
// Kararlar: proje notları, "Temizlik adımı kararları (19 Aralık 2026)".
public class HangfireDashboardSessions(IDataProtectionProvider dataProtectionProvider, ISharedStore store)
{
    public const string CookieName = "atria_hangfire";
    public const string DashboardPath = "/hangfire";
    public const string LoginPath = "/hangfire-login";

    public static readonly TimeSpan TicketLifetime = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    private const string TicketPurpose = "Atria.HangfireDashboard.Ticket";
    private const string SessionPurpose = "Atria.HangfireDashboard.Session";
    private const string UsedTicketKeyPrefix = "hangfire-ticket-used:";

    private readonly ITimeLimitedDataProtector ticketProtector =
        dataProtectionProvider.CreateProtector(TicketPurpose).ToTimeLimitedDataProtector();

    private readonly ITimeLimitedDataProtector sessionProtector =
        dataProtectionProvider.CreateProtector(SessionPurpose).ToTimeLimitedDataProtector();

    // Bilet: rastgele kimlik (tek kullanım için) ve uygulama sahibinin Id'si
    public string CreateTicket(Guid userId)
    {
        string ticketId = Guid.NewGuid().ToString("N");
        return ticketProtector.Protect($"{ticketId}|{userId}", TicketLifetime);
    }

    // Bilet geçerli ve daha önce kullanılmamışsa panel çerezinin değerini verir, değilse null
    public async Task<string?> RedeemTicketAsync(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket) || !TryUnprotect(ticketProtector, ticket, out string payload))
        {
            return null;
        }

        string[] parts = payload.Split('|');
        if (parts.Length != 2 || !Guid.TryParse(parts[1], out Guid userId))
        {
            return null;
        }

        // Tek kullanım: aynı bilet ikinci kez gelirse reddedilir (bilet süresinden uzun tutulur)
        if (!await store.TryTakeAsync(UsedTicketKeyPrefix + parts[0], TicketLifetime * 2))
        {
            return null;
        }

        return sessionProtector.Protect(userId.ToString(), SessionLifetime);
    }

    // Panel çerezi geçerli mi (imzası doğru ve 30 dakika dolmamış)?
    public bool IsValidSession(string? cookieValue)
    {
        return !string.IsNullOrWhiteSpace(cookieValue) && TryUnprotect(sessionProtector, cookieValue, out _);
    }

    private static bool TryUnprotect(ITimeLimitedDataProtector protector, string protectedValue, out string payload)
    {
        try
        {
            payload = protector.Unprotect(protectedValue);
            return true;
        }
        catch (CryptographicException)
        {
            // Bozuk, başka bir amaçla imzalanmış ya da süresi dolmuş
            payload = string.Empty;
            return false;
        }
    }
}