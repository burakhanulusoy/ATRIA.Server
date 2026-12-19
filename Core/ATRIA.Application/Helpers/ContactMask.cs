namespace ATRIA.Application.Helpers;

// Telefon, e-posta ve T.C. kimlik numarasının maskeli hali: kime ait olduğu anlaşılır, tamamı görünmez.
// Bilgi e-postalarında ve Profilim ekranlarında aynı biçim kullanılır.
// Kararlar: proje notları, "Profilim P1b kararları (18 Aralık 2026)".
public static class ContactMask
{
    private const string Hidden = "***";

    // "+905331234560" → "0533 *** ** 60"
    public static string Phone(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return string.Empty;
        }

        string digits = new(phoneNumber.Where(char.IsDigit).ToArray());

        // Ülke kodunu at: 905331234560 → 5331234560
        if (digits.Length == 12 && digits.StartsWith("90", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        // Beklenmeyen biçimde sadece son iki hane görünür
        if (digits.Length != 10)
        {
            return digits.Length > 2 ? Hidden + digits[^2..] : Hidden;
        }

        return $"0{digits[..3]} *** ** {digits[^2..]}";
    }

    // "ahmet.yilmaz@abcyazilim.com" → "ah***@abcyazilim.com" (adın ilk iki harfi ve alan adı görünür)
    public static string Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        int at = email.LastIndexOf('@');
        if (at <= 0)
        {
            return Hidden;
        }

        string localPart = email[..at];
        string domain = email[(at + 1)..];
        int visible = localPart.Length > 2 ? 2 : 1;

        return $"{localPart[..visible]}{Hidden}@{domain}";
    }

    // "12345678204" → "*******8204" (son 4 hane görünür; Profilim P9)
    public static string NationalId(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            return string.Empty;
        }

        string value = nationalId.Trim();
        return value.Length <= 4 ? Hidden : new string('*', value.Length - 4) + value[^4..];
    }
}