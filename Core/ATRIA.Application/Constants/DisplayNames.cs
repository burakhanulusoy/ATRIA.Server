using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Constants;

// Backend'in ürettiği dosyalarda ve mesajlarda görünen Türkçe adlar (tasarımlardaki adlarla aynı).
// Angular kendi ekranlarında aynı adları kendi tarafında tutacak.
public static class DisplayNames
{
    public static string ForRole(string? roleName)
    {
        switch (roleName)
        {
            case RoleNames.Manager: return "Müdür";
            case RoleNames.HumanResources: return "İnsan Kaynakları";
            case RoleNames.DepartmentManager: return "Departman yöneticisi";
            case RoleNames.Employee: return "Çalışan";
            case RoleNames.AppOwner: return "Uygulama sahibi";
            default: return string.Empty;
        }
    }

    public static string ForAccountStatus(AccountStatus status)
    {
        switch (status)
        {
            case AccountStatus.Draft: return "Taslak";
            case AccountStatus.PendingFirstLogin: return "İlk giriş bekleniyor";
            case AccountStatus.Active: return "Aktif";
            case AccountStatus.Closed: return "Kapalı";
            default: return status.ToString();
        }
    }

    public static string ForWorkType(WorkType? workType)
    {
        switch (workType)
        {
            case WorkType.FullTime: return "Tam zamanlı";
            case WorkType.PartTime: return "Yarı zamanlı";
            default: return string.Empty;
        }
    }

    public static string ForContractType(ContractType? contractType)
    {
        switch (contractType)
        {
            case ContractType.Indefinite: return "Belirsiz süreli";
            case ContractType.FixedTerm: return "Belirli süreli";
            default: return string.Empty;
        }
    }

    // ---------- İZİNLER (YENİ) ----------

    public static string ForLeaveType(LeaveType type)
    {
        switch (type)
        {
            case LeaveType.Annual: return "Yıllık izin";
            case LeaveType.Excuse: return "Mazeret izni";
            case LeaveType.Sick: return "Hastalık izni";
            default: return type.ToString();
        }
    }

    public static string ForHalfDay(HalfDayPart halfDay)
    {
        switch (halfDay)
        {
            case HalfDayPart.Morning: return "Sabah";
            case HalfDayPart.Afternoon: return "Öğleden sonra";
            default: return halfDay.ToString();
        }
    }

    // Talebin durumu. Hata mesajlarında ("Talebin durumu: İK onayında") ve ileride Excel/PDF'te.
    public static string ForLeaveStatus(LeaveStatus status)
    {
        switch (status)
        {
            case LeaveStatus.PendingManager: return "Yönetici onayında";
            case LeaveStatus.PendingHumanResources: return "İK onayında";
            case LeaveStatus.Approved: return "Onaylandı";
            case LeaveStatus.Rejected: return "Reddedildi";
            case LeaveStatus.Cancelled: return "İptal edildi";
            default: return status.ToString();
        }
    }
}