using ATRIA.Application.Constants;

namespace ATRIA.Application.Features.Reports.Helpers;

// Raporum ve PDF'i için dönem kuralları (15 Aralık 2026): boşsa bu ay; en fazla 12 ay; bitiş başlangıçtan önce olamaz;
// gelecekte başlayamaz. Bitiş bugünden sonraysa hata değil (rakamlar bugüne kadar, PersonalReportBuilder kırpar).
public static class ReportPeriod
{
    // Hata yoksa null; varsa hatalı alan ve mesaj
    public static ReportPeriodError? TryResolve(DateOnly? from, DateOnly? to, out DateOnly resolvedFrom, out DateOnly resolvedTo)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();

        // Boş tarihler: bitiş bugün, başlangıç bitişin ayının 1'i (bu ay)
        resolvedTo = to ?? today;
        resolvedFrom = from ?? new DateOnly(resolvedTo.Year, resolvedTo.Month, 1);

        if (resolvedFrom > today)
        {
            return new ReportPeriodError("From", "Rapor dönemi gelecekte başlayamaz.");
        }

        if (resolvedTo < resolvedFrom)
        {
            return new ReportPeriodError("To", "Dönemin bitişi başlangıcından önce olamaz.");
        }

        if (resolvedTo >= resolvedFrom.AddMonths(12))
        {
            return new ReportPeriodError("To", "Rapor dönemi en fazla 12 ay olabilir.");
        }

        return null;
    }
}

public record ReportPeriodError(string PropertyName, string Message);