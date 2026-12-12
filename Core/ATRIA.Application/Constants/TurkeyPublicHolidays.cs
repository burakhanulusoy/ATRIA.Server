namespace ATRIA.Application.Constants;

// Türkiye'nin tarihi her yıl AYNI olan resmî tatilleri.
// Dinî bayramlar her yıl değiştiği için burada yok; İK onları elle ekler.
public static class TurkeyPublicHolidays
{
    public static readonly IReadOnlyList<(int Month, int Day, string Name, bool IsHalfDay)> Fixed =
    [
        (1, 1, "Yılbaşı", false),
        (4, 23, "Ulusal Egemenlik ve Çocuk Bayramı", false),
        (5, 1, "Emek ve Dayanışma Günü", false),
        (5, 19, "Atatürk'ü Anma, Gençlik ve Spor Bayramı", false),
        (7, 15, "Demokrasi ve Millî Birlik Günü", false),
        (8, 30, "Zafer Bayramı", false),
        (10, 28, "Cumhuriyet Bayramı Arifesi", true),     // Öğleden sonra tatil
        (10, 29, "Cumhuriyet Bayramı", false)
    ];
}