using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using ATRIA.Application.Helpers;
using System.Net;

namespace ATRIA.Application.Features.SecurityMonitoring.Services;

// Saldırı uyarılarının sınırı. İşaretler bütün API'lerde ortak (ISharedStore): iki API aynı saldırıyı görse de bir uyarı gider.
//   Uygulama sahibi (e-posta ve bildirim): aynı saldırı için saatte bir, hepsi için saatte en fazla 5
//     (birçok adresten gelen saldırı posta kutusunu ve SMTP hesabını doldurmasın; hepsi panelde zaten görünür).
//   Müdür (bildirim): şirketinde aynı tür saldırı için saatte bir. Her uyarı işlem kaydında zaten görünür.
public class SecurityAlertThrottle(ISharedStore store)
{
    public async Task<bool> TryTakeForOwnerAsync(SecurityAttentionKind kind, IPAddress? ipAddress)
    {
        string attackKey = $"security-alert:owner:{kind}:{AddressKey.Create(ipAddress)}";
        if (!await store.TryTakeAsync(attackKey, SecurityRules.EmailWindow))
        {
            return false;
        }

        // Saatte 5 uyarı = 5 bilet. Alınan bilet 1 saat sonra kendiliğinden geri gelir.
        for (int ticket = 1; ticket <= SecurityRules.MaxEmailsPerWindow; ticket++)
        {
            if (await store.TryTakeAsync($"security-alert:owner-ticket:{ticket}", SecurityRules.EmailWindow))
            {
                return true;
            }
        }

        await store.RemoveAsync(attackKey);   // Uyarı gitmedi: bilet boşalınca bu saldırınınki gidebilsin
        return false;
    }

    public async Task<bool> TryTakeForCompanyAsync(Guid companyId, SecurityAttentionKind kind)
    {
        return await store.TryTakeAsync($"security-alert:company:{companyId:N}:{kind}", SecurityRules.EmailWindow);
    }
}