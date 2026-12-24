using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Asistan'ın mesajları (onaylı AssistantStates ve CompanyAiStates tasarımları).
// Çalışana "sen", müdüre yapay zekâ hakkı mesajlarında "siz" denir.
public static class AssistantTexts
{
    public static string Welcome(string firstName)
    {
        return $"Merhaba {firstName}. Toplantı özetlerini ve hatırlatmaları buradan göndereceğim. Bana soru da sorabilirsin.";
    }

    public static string ForQuestion(AssistantQuestion question)
    {
        switch (question)
        {
            case AssistantQuestion.LeaveBalance: return "Kaç gün iznim kaldı?";
            case AssistantQuestion.WeekTasks: return "Bu hafta görevlerim ne?";
            case AssistantQuestion.OnLeaveToday: return "Bugün kim izinli?";
            default: return question.ToString();
        }
    }

    // ---------- GÖREVLER ----------

    // tasks: bu kişinin onay bekleyen ve onaylayıcının henüz okumadığı görevleri
    public static AssistantContent TasksAwaitingApproval(string assigneeName, IReadOnlyList<AssistantLine> tasks)
    {
        string title = tasks.Count == 1
            ? $"{assigneeName} bir görevi bitirdi"
            : $"{assigneeName} {tasks.Count} görevi bitirdi";

        return new AssistantContent(title, "Senin onayını bekliyor.", tasks,
            new AssistantAction(AssistantActionKind.OpenTaskApprovals, "Onaya git"));
    }

    public static AssistantContent TaskReturned(WorkTask task, string reviewerName, string note)
    {
        return new AssistantContent(
            $"{reviewerName} görevi geri gönderdi",
            $"“{task.Title}”: “{note}”",
            Action: new AssistantAction(AssistantActionKind.OpenTask, "Görevi aç", task.Id));
    }

    public static AssistantContent MeetingTasksCancelled(Meeting meeting, int cancelledCount)
    {
        string text = cancelledCount == 1
            ? "Cevap alınamayan 1 görev iptal oldu. İstersen kişiye yeniden verebilirsin."
            : $"Cevap alınamayan {cancelledCount} görev iptal oldu. İstersen kişilere yeniden verebilirsin.";

        return new AssistantContent($"{meeting.Title} kendiliğinden kapandı", text,
            Action: new AssistantAction(AssistantActionKind.OpenMeetingMinutes, "Tutanağı aç", meeting.Id));
    }

    // ---------- TOPLANTI ÖZETİ ----------

    // ownTasks: bu kişiye düşen görevler. Aynı etiketli satırlar Angular'da tek başlık altında durur.
    public static AssistantContent MeetingSummaryReady(
        Meeting meeting, MeetingSummaryContent summary, IReadOnlyList<MeetingMinutesTaskRow> ownTasks)
    {
        DateTime startedAt = AppTimeZone.ToTurkeyTime(meeting.StartedAt);
        int minutes = MeetingHistoryDates.DurationMinutes(meeting.StartedAt, meeting.EndedAt);

        List<AssistantLine> lines =
        [
            new AssistantLine($"{AssistantDates.DayName(DateOnly.FromDateTime(startedAt))} {startedAt:HH:mm}, {minutes} dk", "Toplantı"),
            .. summary.Decisions.Select(d => new AssistantLine(d, "Alınan kararlar")),
            .. ownTasks.Select(t => new AssistantLine($"{t.Title}, {AssistantDates.DayName(t.DueDate)}", "Sana düşen görev", t.Id))
        ];

        return new AssistantContent($"{MeetingName(meeting)} özeti", summary.Overview, lines,
            new AssistantAction(AssistantActionKind.OpenMeetingMinutes, "Özetin tamamı", meeting.Id));
    }

    public static AssistantContent MeetingSummaryFailed(Meeting meeting)
    {
        return new AssistantContent(
            $"{MeetingName(meeting)} özeti çıkarılamadı",
            "Yapay zekâ cevap vermedi. 24 saat içinde yeniden deneyebilirsin, sonra konuşma metni silinir.",
            Action: new AssistantAction(AssistantActionKind.OpenMeetingMinutes, "Tutanağı aç", meeting.Id));
    }

    public static AssistantContent MeetingSummaryShared(Meeting meeting, string sharedByFirstName)
    {
        DateOnly date = DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(meeting.StartedAt));

        return new AssistantContent(
            $"{sharedByFirstName} seninle bir özet paylaştı",
            $"{meeting.Title}, {AssistantDates.DayName(date)}. Katılamadığın toplantıda alınan kararlar ve açık kalan konular.",
            Action: new AssistantAction(AssistantActionKind.OpenMeetingSummary, "Özeti oku", meeting.Id));
    }

    // "Sprint Planlama toplantısının"; adında zaten geçiyorsa tekrarlanmaz: "Haftalık ekip toplantısının"
    private static string MeetingName(Meeting meeting)
    {
        bool endsWithMeeting = meeting.Title.EndsWith("toplantı", StringComparison.OrdinalIgnoreCase)
            || meeting.Title.EndsWith("toplantısı", StringComparison.OrdinalIgnoreCase);

        return endsWithMeeting ? $"{meeting.Title}nın" : $"{meeting.Title} toplantısının";
    }

    // ---------- YAPAY ZEKÂ HAKKI (müdüre, tutar yazılmaz) ----------

    public static AssistantContent AiLimitWarning(int percentUsed, DateOnly renewsOn)
    {
        return new AssistantContent(
            "Yapay zekâ hakkınız azalıyor",
            $"Bu ay yüzde {percentUsed} kullanıldı. Dolarsa not alma ve özet {AssistantDates.Until(renewsOn)} kadar durur. İsterseniz şimdiden ek kullanım isteyin.",
            Action: RequestExtra());
    }

    public static AssistantContent AiLimitReached(DateOnly renewsOn)
    {
        return new AssistantContent(
            "Bu ayki yapay zekâ hakkınız doldu",
            $"Hakkınız {AssistantDates.On(renewsOn)} yenilenir. Beklemek istemezseniz ek kullanım isteyin.",
            Action: RequestExtra());
    }

    // isActive false: ek hak geldi ama yapay zekâ başka bir nedenle kapalı (durdurulmuş, müdür kapatmış)
    public static AssistantContent AiExtraGranted(DateOnly validUntil, bool isActive)
    {
        string validity = $"Ek hak {AssistantDates.Until(validUntil)} kadar geçerli.";
        return new AssistantContent("Ek kullanım hakkınız açıldı", isActive ? $"Yapay zekâ çalışıyor. {validity}" : validity);
    }

    private static AssistantAction RequestExtra()
    {
        return new AssistantAction(AssistantActionKind.RequestAiExtra, "Ek kullanım iste");
    }
}