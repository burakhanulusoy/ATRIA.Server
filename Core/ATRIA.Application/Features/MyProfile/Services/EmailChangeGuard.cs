using ATRIA.Application.Constants;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.MyProfile.Services;

// E-postayı değiştir (P6) kuralları: 24 saat kuralı ve yeni adresin uygunluğu. 1. adımda ve onayda (3. adım) kontrol edilir.
// Kararlar: proje notları, "Profilim P6 kararları (18 Aralık 2026)".
public class EmailChangeGuard(UserManager<AppUser> userManager)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static readonly TimeSpan Cooldown = TimeSpan.FromHours(24);

    // Yeni adres karşılaştırma ve kayıt için tek biçimde: boşluksuz, küçük harf
    public static string Normalize(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    // Telefon son 24 saatte değiştiyse (kendisi ya da İK) e-posta değiştirilemez. Uygunsa null.
    public static string? CheckCooldown(AppUser user, DateTime nowUtc)
    {
        if (user.PhoneChangedAt is not DateTime phoneChangedAt || nowUtc - phoneChangedAt >= Cooldown)
        {
            return null;
        }

        string availableAt = AppTimeZone.ToTurkeyTime(phoneChangedAt + Cooldown).ToString("d MMMM HH:mm", Turkish);
        return ProfileMessages.EmailCooldown(availableAt);
    }

    // Yeni adres şu ankinden farklı ve başka bir hesapta değil mi? Uygunsa null. (Biçim validator'da.)
    public async Task<string?> CheckNewEmailAsync(AppUser user, string newEmail)
    {
        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            return ProfileMessages.EmailSameAsCurrent;
        }

        // Identity'de e-posta bütün uygulamada tekil (RequireUniqueEmail), şirketten bağımsız
        AppUser? owner = await userManager.FindByEmailAsync(newEmail);
        return owner is not null && owner.Id != user.Id ? ProfileMessages.EmailTaken : null;
    }
}