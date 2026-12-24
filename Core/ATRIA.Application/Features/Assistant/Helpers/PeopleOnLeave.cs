using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Bugün izinli olanların yazılışı. İznin türü ve nedeni hiçbir yerde yazılmaz.
public static class PeopleOnLeave
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "Ayşe Koç", yarım günse "Ayşe Koç (öğleden sonra)". leaves: bu kişinin bugünkü onaylı izinleri.
    public static string Describe(string fullName, IEnumerable<LeaveRow> leaves)
    {
        List<LeaveRow> rows = leaves.ToList();
        return rows.Count == 1 && rows[0].HalfDay is HalfDayPart part
            ? $"{fullName} ({DisplayNames.ForHalfDay(part).ToLower(Turkish)})"
            : fullName;
    }

    // Mesai başında yok mu? Tam gün ya da sabah izinli.
    public static bool IsAwayInTheMorning(IEnumerable<LeaveRow> leaves)
    {
        return leaves.Any(l => l.HalfDay is null or HalfDayPart.Morning);
    }
}