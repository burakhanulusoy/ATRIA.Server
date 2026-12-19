using System.Security.Cryptography;

namespace ATRIA.Application.Features.People.Helpers;

// 12 karakterlik geçici şifre. Şifre kurallarımıza uyar (büyük harf, küçük harf, rakam; en az 8).
// Karışan karakterler YOK: I/l/1 ve O/0. Kişi e-postadan okuyup yazarken hata yapmasın.
// RandomNumberGenerator: tahmin edilemeyen (kriptografik) rastgelelik. Random sınıfı şifre için güvenli DEĞİL.
public static class TemporaryPasswordGenerator
{
    private const string UpperCase = "ABCDEFGHJKLMNPQRSTUVWXYZ";      // I ve O yok
    private const string LowerCase = "abcdefghijkmnopqrstuvwxyz";     // l yok
    private const string Digits = "23456789";                         // 0 ve 1 yok
    public const int Length = 12;   // "Yeni şirket kur" önizlemesi de gösterir ("Otomatik, 12 karakter")

    public static string Create()
    {
        char[] password = new char[Length];

        // Her türden en az bir karakter garanti
        password[0] = Pick(UpperCase);
        password[1] = Pick(LowerCase);
        password[2] = Pick(Digits);

        string allCharacters = UpperCase + LowerCase + Digits;
        for (int i = 3; i < Length; i++)
        {
            password[i] = Pick(allCharacters);
        }

        // Garanti karakterler hep başta durmasın diye karıştır
        RandomNumberGenerator.Shuffle(password.AsSpan());
        return new string(password);
    }

    private static char Pick(string characters)
    {
        return characters[RandomNumberGenerator.GetInt32(characters.Length)];
    }
}