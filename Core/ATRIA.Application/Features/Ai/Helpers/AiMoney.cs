using System.Globalization;

namespace ATRIA.Application.Features.Ai.Helpers;

public static class AiMoney
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "$21,75"
    public static string Format(decimal usd)
    {
        return $"${usd.ToString("N2", Turkish)}";
    }
}


