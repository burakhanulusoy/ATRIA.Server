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

    public static string ForSubscriptionPlan(SubscriptionPlan plan)
    {
        switch (plan)
        {
            case SubscriptionPlan.Trial: return "Deneme";
            case SubscriptionPlan.Starter: return "Başlangıç";
            case SubscriptionPlan.Standard: return "Standart";
            case SubscriptionPlan.Enterprise: return "Kurumsal";
            default: return plan.ToString();
        }
    }


    public static string ForSuspensionReason(CompanySuspensionReason reason)
    {
        switch (reason)
        {
            case CompanySuspensionReason.PaymentMissing: return "Ödeme yapılmadı";
            case CompanySuspensionReason.CompanyRequest: return "Şirketin isteği";
            case CompanySuspensionReason.Other: return "Diğer";
            case CompanySuspensionReason.SubscriptionExpired: return "Abonelik süresi doldu";
            default: return reason.ToString();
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


    // ---------- TOPLANTILAR (geçmiş, tutanak, Excel, PDF) ----------
    public static string ForMeetingType(MeetingType type)
    {
        switch (type)
        {
            case MeetingType.Department: return "Departman toplantısı";
            case MeetingType.Company: return "Şirket geneli";
            case MeetingType.Secret: return "Gizli toplantı";
            default: return type.ToString();
        }
    }

    public static string ForMeetingEndReason(MeetingEndReason? reason)
    {
        switch (reason)
        {
            case MeetingEndReason.EndedByOwner: return "Yönetici bitirdi";
            case MeetingEndReason.AutoClosed: return "Herkes ayrıldı, kendiliğinden kapandı";
            default: return string.Empty;
        }
    }

    public static string ForAttendance(MeetingAttendance attendance)
    {
        switch (attendance)
        {
            case MeetingAttendance.Attended: return "Katıldı";
            case MeetingAttendance.Removed: return "Toplantıdan çıkarıldı";
            case MeetingAttendance.Absent: return "Davet edildi, katılmadı";
            default: return attendance.ToString();
        }
    }

    // Görevlerim'deki durum. Gecikti ayrı bir durum değil: bitişi geçmiş Yapılacak görev.
    public static string ForWorkTaskStatus(WorkTaskStatus status, bool isOverdue)
    {
        switch (status)
        {
            case WorkTaskStatus.ToDo: return isOverdue ? "Gecikti" : "Yapılacak";
            case WorkTaskStatus.AwaitingApproval: return "Onay bekliyor";
            case WorkTaskStatus.Done: return "Yapıldı";
            default: return status.ToString();
        }
    }

    // Tutanaktaki görevin son hâli: kişiye düştüyse Görevlerim'deki durumu (status dolu), düşmediyse neden düşmediği
    public static string ForMeetingTaskOutcome(MeetingTaskState state, WorkTaskStatus? status, bool isOverdue)
    {
        if (status is not null)
        {
            return ForWorkTaskStatus(status.Value, isOverdue);
        }

        switch (state)
        {
            case MeetingTaskState.Withdrawn: return "Kaldırıldı";
            case MeetingTaskState.Cancelled: return "İptal oldu";
            case MeetingTaskState.Pending: return "Yanıt bekleniyor";
            case MeetingTaskState.Accepted: return "Kabul edildi";
            case MeetingTaskState.Rejected: return "Reddedildi";
            default: return state.ToString();
        }
    }

    // Görev geçmişindeki olay (tutanaktaki "kim, ne zaman, ne yaptı")
    public static string ForWorkTaskAction(WorkTaskAction action)
    {
        switch (action)
        {
            case WorkTaskAction.Assigned: return "Görevi verdi";
            case WorkTaskAction.Accepted: return "Kabul etti";
            case WorkTaskAction.Rejected: return "Reddetti";
            case WorkTaskAction.Edited: return "Görevi düzenledi, tekrar sordu";
            case WorkTaskAction.Reassigned: return "Görevi başkasına verdi";
            case WorkTaskAction.Withdrawn: return "Görevi kaldırdı";
            case WorkTaskAction.CancelRequested: return "İptal istedi";
            case WorkTaskAction.CancelApproved: return "İptal isteğini kabul etti";
            case WorkTaskAction.CancelDeclined: return "İptal isteğini reddetti";
            case WorkTaskAction.AutoCancelled: return "Görev iptal oldu";
            case WorkTaskAction.Completed: return "\"Yaptım\" dedi";
            case WorkTaskAction.CompletionUndone: return "\"Yaptım\"ı geri aldı";
            case WorkTaskAction.Approved: return "Onayladı";
            case WorkTaskAction.Returned: return "Onaylamadı, geri gönderdi";
            default: return action.ToString();
        }
    }


    // İşlem kaydının kategorisi (Excel ve süzgeç açıklaması)
    public static string ForAuditCategory(AuditCategory category)
    {
        switch (category)
        {
            case AuditCategory.People: return "Kişiler";
            case AuditCategory.Leaves: return "İzinler";
            case AuditCategory.Viewing: return "Görüntüleme ve indirme";
            case AuditCategory.Security: return "Güvenlik";
            case AuditCategory.CompanySettings: return "Şirket ayarları";
            case AuditCategory.Departments: return "Departmanlar";
            default: return category.ToString();
        }
    }

    // İşlem kaydının önemi
    public static string ForAuditSeverity(AuditSeverity severity)
    {
        switch (severity)
        {
            case AuditSeverity.Info: return "Bilgi";
            case AuditSeverity.Important: return "Önemli";
            case AuditSeverity.Critical: return "Kritik";
            default: return severity.ToString();
        }
    }

}