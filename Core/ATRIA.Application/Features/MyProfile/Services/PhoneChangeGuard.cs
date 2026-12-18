using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.MyProfile.Services;

// Telefonu değiştir (P7) kuralları: 24 saat kuralı ve yeni numaranın uygunluğu. 1. adımda, 2. adımda ve onayda kontrol edilir.
// Biçim (sadece Türkiye cep, +905XXXXXXXXX) validator'da.
// Kararlar: proje notları, "Profilim P7 kararları (18 Aralık 2026)".
public class PhoneChangeGuard(IUserReadService userReadService)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // E-postayla aynı süre: biri değişince diğeri 24 saat değişmez
    public static readonly TimeSpan Cooldown = TimeSpan.FromHours(24);

    public static string Normalize(string phoneNumber)
    {
        return phoneNumber.Trim();
    }

    // E-posta son 24 saatte değiştiyse (kendisi ya da İK) telefon değiştirilemez. Uygunsa null.
    public static string? CheckCooldown(AppUser user, DateTime nowUtc)
    {
        if (user.EmailChangedAt is not DateTime emailChangedAt || nowUtc - emailChangedAt >= Cooldown)
        {
            return null;
        }

        string availableAt = AppTimeZone.ToTurkeyTime(emailChangedAt + Cooldown).ToString("d MMMM HH:mm", Turkish);
        return ProfileMessages.PhoneCooldown(availableAt);
    }

    // Yeni numara şu ankinden farklı ve şirkette başka bir hesapta değil mi? Uygunsa null.
    public async Task<string?> CheckNewPhoneAsync(AppUser user, string newPhoneNumber, CancellationToken cancellationToken)
    {
        if (string.Equals(user.PhoneNumber, newPhoneNumber, StringComparison.Ordinal))
        {
            return ProfileMessages.PhoneSameAsCurrent;
        }

        // Tekillik şirket içinde (P1a, kısmi tekil indeksle aynı kural). Şirketsiz hesapta (uygulama sahibi) bakılacak şirket yok.
        if (user.CompanyId is Guid companyId
            && await userReadService.IsPhoneNumberTakenAsync(companyId, newPhoneNumber, user.Id, cancellationToken))
        {
            return PhoneNumberMessages.Taken;
        }

        return null;
    }
}