using ATRIA.Application.Features.Reports.Results;

namespace ATRIA.Application.Features.Reports.Helpers;

// Yöneticinin kişi raporunda izin türleri gizli (KVKK; hastalık izni özel nitelikli veri).
// Günlerde tür kalkar (gün yine "İzinli" / "Yarım gün izin"); izin kartında sadece toplam kalır.
public static class ReportPrivacy
{
    public static void HideLeaveTypes(PersonalReportResult report)
    {
        foreach (ReportDayResult day in report.Days)
        {
            day.LeaveType = null;
        }

        report.LeaveDays.Annual = null;
        report.LeaveDays.Excuse = null;
        report.LeaveDays.Sick = null;
    }
}