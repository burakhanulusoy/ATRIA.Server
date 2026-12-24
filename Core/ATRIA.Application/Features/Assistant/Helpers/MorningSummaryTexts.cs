using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Sabah özetinin satırları (onaylı AssistantChat ve AssistantStates tasarımları)
public static class MorningSummaryTexts
{
    private const int MaxNames = 5;

    public static string Title(string firstName)
    {
        return $"Günaydın {firstName}, bugün seni bekleyenler";
    }

    // Bugün yazılmayacaksa null: geciken görev ilk gün ve haftada bir, diğerleri 3 gün kala ve bittiği gün
    public static AssistantLine? ForTask(WorkTask task, ReminderCalendar calendar)
    {
        DateOnly today = calendar.Today;

        if (task.DueDate < today)
        {
            bool isToday = calendar.IsDue(task.DueDate.AddDays(1)) || calendar.IsWeeklyReminderDay();
            return isToday ? new AssistantLine($"{task.Title}, {AssistantDates.Overdue(task.DueDate, today)}", "Gecikti", task.Id) : null;
        }

        // Bugün bitenler ve sonraki iş gününden önce bitenler (cuma günü, pazar biten görev de yazılır)
        bool endsBeforeNextWorkDay = task.DueDate < calendar.NextWorkDay();
        if (!endsBeforeNextWorkDay && !calendar.IsDue(task.DueDate.AddDays(-3)))
        {
            return null;
        }

        int daysLeft = task.DueDate.DayNumber - today.DayNumber;
        switch (daysLeft)
        {
            case 0: return new AssistantLine(task.Title, "Bugün bitiyor", task.Id);
            case 1: return new AssistantLine(task.Title, "Yarın bitiyor", task.Id);
            default: return new AssistantLine($"{task.Title}, {AssistantDates.DayName(task.DueDate)}", $"{daysLeft} gün kaldı", task.Id);
        }
    }

    // Bitişe 30 ve 7 gün kala, bittiği gün, sonra haftada bir. Diğer günlerde null.
    public static AssistantLine? ForDocument(ExpiringDocumentRow document, ReminderCalendar calendar)
    {
        DateOnly today = calendar.Today;
        bool isToday = calendar.IsDue(document.ExpiresOn.AddDays(-30))
            || calendar.IsDue(document.ExpiresOn.AddDays(-7))
            || calendar.IsDue(document.ExpiresOn)
            || (document.ExpiresOn < today && calendar.IsWeeklyReminderDay());

        if (!isToday)
        {
            return null;
        }

        string name = document.Kind == ExpiringDocumentKind.HealthReport ? "sağlık raporu" : "iş sözleşmesi";
        return new AssistantLine($"{TurkishSuffix.Genitive(document.FullName)} {name} {DescribeEnd(document.ExpiresOn, today)}", "Belge");
    }

    // "2 görev, 3 izin talebi"
    public static AssistantLine WaitingForApproval(int taskCount, int leaveCount)
    {
        var parts = new List<string>();
        if (taskCount > 0)
        {
            parts.Add($"{taskCount} görev");
        }

        if (leaveCount > 0)
        {
            parts.Add($"{leaveCount} izin talebi");
        }

        return new AssistantLine(string.Join(", ", parts), "Onayında");
    }

    // approverName boşsa görevler farklı kişilerin onayında
    public static AssistantLine OwnTasksAwaitingApproval(int count, string? approverName)
    {
        string text = approverName is null ? $"{count} görevin onay bekliyor" : $"{count} görevin {TurkishSuffix.Genitive(approverName)} onayında";
        return new AssistantLine(text, "Onay bekleyen");
    }

    // "Ayşe Koç, Elif Kaya ve 4 kişi daha"
    public static AssistantLine OnLeaveToday(IReadOnlyList<string> names)
    {
        string text = string.Join(", ", names.Take(MaxNames));
        int hiddenCount = names.Count - MaxNames;
        return new AssistantLine(hiddenCount > 0 ? $"{text} ve {hiddenCount} kişi daha" : text, "Bugün izinli");
    }

    private static string DescribeEnd(DateOnly expiresOn, DateOnly today)
    {
        int daysLeft = expiresOn.DayNumber - today.DayNumber;
        switch (daysLeft)
        {
            case < 0: return $"{AssistantDates.On(expiresOn)} bitti";
            case 0: return "bugün bitiyor";
            case 1: return "yarın bitiyor";
            default: return $"{daysLeft} gün sonra bitiyor";
        }
    }
}