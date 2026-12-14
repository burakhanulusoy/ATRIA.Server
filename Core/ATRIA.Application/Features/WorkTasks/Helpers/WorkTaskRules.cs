using ATRIA.Application.Constants;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.WorkTasks.Helpers;

// Görev modülünün ortak kuralları TEK yerde
public static class WorkTaskRules
{
    public const int TitleMaxLength = 200;
    public const int NoteMaxLength = 2000;

    // Gecikti mi? Sadece "Yapılacak" görev gecikir. "Onay bekliyor" gecikmiş sayılmaz:
    // kişi işini zamanında bitirdi, bekleyen yöneticinin onayı.
    public static bool IsOverdue(WorkTaskStatus status, DateOnly dueDate, DateOnly today)
    {
        return status == WorkTaskStatus.ToDo && dueDate < today;
    }

    // Geç mi yapıldı? Kişinin "Yaptım" dediği güne (Türkiye saati) göre; onayın ne zaman geldiği sayılmaz
    // (14 Aralık 2026 kararı: onaylayıcının gecikmesi kişiye yazılmaz). "Yaptım" denmediyse false.
    public static bool CompletedLate(DateTime? completedAtUtc, DateOnly dueDate)
    {
        if (completedAtUtc is null)
        {
            return false;
        }

        return DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(completedAtUtc.Value)) > dueDate;
    }
}