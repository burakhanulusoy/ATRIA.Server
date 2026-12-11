namespace ATRIA.Application.Features.People.Helpers;

// T.C. kimlik numarası doğrulama (resmi algoritma). Numaranın GERÇEK bir kişiye ait olduğunu söylemez;
// sadece yazım hatasını yakalar (yanlış ya da eksik yazılmış bir hane gibi). Gerçek kişi doğrulaması
// NVİ (MERNİS) servisiyle yapılır, o bizim kapsamımızda değil.
//
// Kurallar:
// 1) 11 hane, hepsi rakam, ilk hane 0 olamaz.
// 2) 10. hane = ((1+3+5+7+9. hanelerin toplamı) * 7 - (2+4+6+8. hanelerin toplamı)) mod 10
// 3) 11. hane = (ilk 10 hanenin toplamı) mod 10
public static class NationalIdChecker
{
    public static bool IsValid(string? nationalId)
    {
        if (nationalId is null || nationalId.Length != 11 || !nationalId.All(char.IsAsciiDigit) || nationalId[0] == '0')
        {
            return false;
        }

        // Karakterleri sayıya çevir: '7' - '0' = 7
        int[] digits = nationalId.Select(c => c - '0').ToArray();

        int oddSum = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];    // 1, 3, 5, 7, 9. haneler
        int evenSum = digits[1] + digits[3] + digits[5] + digits[7];               // 2, 4, 6, 8. haneler

        // Sonuç eksi çıkabilir (örneğin -3). C#'ta -3 % 10 = -3 olur; +10 ve tekrar % 10 ile 7'ye çeviriyoruz.
        int tenthDigit = ((oddSum * 7 - evenSum) % 10 + 10) % 10;
        if (digits[9] != tenthDigit)
        {
            return false;
        }

        int eleventhDigit = digits.Take(10).Sum() % 10;
        return digits[10] == eleventhDigit;
    }
}