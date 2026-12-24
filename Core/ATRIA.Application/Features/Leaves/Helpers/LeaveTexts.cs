using System.Globalization;

namespace ATRIA.Application.Features.Leaves.Helpers;

// İzinle ilgili metinlerin ortak parçaları
public static class LeaveTexts
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "24 iş günü", "4,5 iş günü"
    public static string FormatDays(decimal days)
    {
        return $"{days.ToString("0.##", Turkish)} iş günü";
    }
}