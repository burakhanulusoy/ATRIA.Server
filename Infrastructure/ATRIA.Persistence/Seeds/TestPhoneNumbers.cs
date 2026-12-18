using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Seeds;

// SADECE geliştirme verisi: telefonu boş olan kullanıcılara sahte ama geçerli biçimde, birbirinden farklı numara verir.
// Açılmış hesapta telefon zorunlu ve şirket içinde tek olduğu için test kullanıcılarının da birer numarası olmalı.
// Sadece boş olanlara yazılır: elle girilen gerçek numaralara dokunulmaz. Birden fazla kez çalışması güvenli.
internal static class TestPhoneNumbers
{
    // +90555000 ve 4 hane = 13 karakter (+905XXXXXXXXX biçimi). 0001'den başlar, kullanılanlar atlanır.
    private const string Prefix = "+90555000";
    private const int MaxSuffix = 9999;

    public static async Task FillMissingAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        List<AppUser> usersWithoutPhone = await context.Users
            .Where(u => u.PhoneNumber == null || u.PhoneNumber == string.Empty)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        if (usersWithoutPhone.Count == 0)
        {
            return;
        }

        HashSet<string> usedNumbers = (await context.Users
                .Where(u => u.PhoneNumber != null && u.PhoneNumber.StartsWith(Prefix))
                .Select(u => u.PhoneNumber!)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        int suffix = 1;
        foreach (AppUser user in usersWithoutPhone)
        {
            string number = NextFreeNumber(usedNumbers, ref suffix);
            user.PhoneNumber = number;
            usedNumbers.Add(number);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static string NextFreeNumber(HashSet<string> usedNumbers, ref int suffix)
    {
        for (; suffix <= MaxSuffix; suffix++)
        {
            string candidate = $"{Prefix}{suffix:D4}";
            if (!usedNumbers.Contains(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Test telefon numaraları tükendi.");
    }
}