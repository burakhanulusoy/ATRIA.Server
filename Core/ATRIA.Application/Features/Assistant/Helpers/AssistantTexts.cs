using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Application.Features.Assistant.Validators;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Assistant.Helpers;

// Asistan'ın mesajları (onaylı AssistantStates2, AssistantHelp ve CompanyAiStates tasarımları).
// Çalışana "sen", müdüre yapay zekâ hakkı mesajlarında "siz" denir.
public static class AssistantTexts
{
    public const string NoQuestionsLeft = "Bugünkü soru hakkın bitti. Yarın yeniden sorabilirsin.";

    public static string Welcome(string firstName)
    {
        return $"Merhaba {firstName}. Toplantı özetlerini ve hatırlatmaları buradan göndereceğim. Toplantıların hakkında soru sorabilir, yazılarını bana düzelttirebilirsin.";
    }

    public static string ForQuestion(AssistantQuestion question)
    {
        switch (question)
        {
            case AssistantQuestion.LeaveBalance: return "Kaç gün iznim kaldı?";
            case AssistantQuestion.WeekTasks: return "Bu hafta görevlerim ne?";
            case AssistantQuestion.OnLeaveToday: return "Bugün kim izinli?";
            case AssistantQuestion.LastMeeting: return "Son toplantıda ne konuşuldu?";
            default: return question.ToString();
        }
    }

    // ---------- YAZARAK SORULANLAR ----------

    // Uydurma cevap yerine
    public static AssistantContent NothingFound()
    {
        return new AssistantContent("Görebildiğin toplantılarda bu konuda bilgi bulamadım.", CanRate: true, UseInFollowUp: true);
    }

    // Gündem taslağı istendi ama açık konu yok
    public static AssistantContent NothingLeftOpen()
    {
        return new AssistantContent("Görebildiğin toplantılarda bu konuda açık kalan bir şey bulamadım.", CanRate: true, UseInFollowUp: true);
    }

    // Kişi yazısını sonraki mesajda yapıştırırsa ilk isteğiyle birleşir
    public static AssistantContent WritingIsMissing()
    {
        return new AssistantContent("Hangi yazı? Yazını buraya yapıştır, istediğini yapayım.", UseInFollowUp: true);
    }

    // Yapamadığında ne yapabildiğini söyler
    public static AssistantContent OutOfScope()
    {
        return new AssistantContent("Bunda yardımcı olamam. Toplantıların, iznin, görevlerin ve yazıların için buradayım.", Action: OpenHelp());
    }

    // "Sprint Planlama, 3 Aralık 2026". Tutanağı göremeyen kişide sadece özet açılır.
    public static AssistantAction MeetingSource(Meeting meeting, bool canOpenMinutes)
    {
        DateOnly date = DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(meeting.StartedAt));

        return new AssistantAction(
            canOpenMinutes ? AssistantActionKind.OpenMeetingMinutes : AssistantActionKind.OpenMeetingSummary,
            $"{meeting.Title}, {AssistantDates.WithYear(date)}",
            meeting.Id);
    }

    // Hazır cevaplar
    public static AssistantContent ForIntent(AssistantIntent intent, string firstName)
    {
        switch (intent)
        {
            case AssistantIntent.OthersRecords:
                return new AssistantContent(
                    "Başkasının izin, rapor ve dosya bilgisini paylaşamam. İstersen bugün kimin izinli olduğunu söyleyebilirim.",
                    Suggestion: new AssistantSuggestion(AssistantQuestion.OnLeaveToday, ForQuestion(AssistantQuestion.OnLeaveToday)));
            case AssistantIntent.PersonOpinion:
                return new AssistantContent("Kişiler hakkında değerlendirme yapamam. Toplantılarda alınan kararları ve verilen görevleri sorabilirsin.");
            case AssistantIntent.Help:
                return new AssistantContent(
                    "Toplantılarındaki kararları ve açık konuları bulurum, seni toplantıya hazırlarım. Yazını düzeltir, kısaltır, çevirir, "
                        + "taslak hazırlarım. İznini, görevlerini ve bugün kimin izinli olduğunu da söylerim.",
                    Action: OpenHelp());
            case AssistantIntent.Greeting:
                return new AssistantContent(
                    $"Merhaba {firstName}. Toplantıların, iznin ve görevlerin hakkında sorabilir, yazılarını bana düzelttirebilirsin.",
                    Action: OpenHelp());
            case AssistantIntent.Thanks:
                return new AssistantContent("Rica ederim.");
            case AssistantIntent.Unclear:
                // Kişi sadece konuyu yazarsa ("giriş ekranı") ilk sorusuyla birleşsin
                return new AssistantContent("Hangi toplantı ya da konu için? Örneğin “giriş ekranı” yazabilirsin.", UseInFollowUp: true);
            default:
                return OutOfScope();
        }
    }

    private static AssistantAction OpenHelp()
    {
        return new AssistantAction(AssistantActionKind.OpenAssistantHelp, "Neler yapabilirim?");
    }

    // Soru cevaplanamadı: sohbete yazılmaz, yazı kutusunun üstünde görünür
    public static string ForFailure(AiFailureKind failure)
    {
        switch (failure)
        {
            case AiFailureKind.CompanyClosed: return "Şirketinde yapay zekâ özellikleri kapalı.";
            case AiFailureKind.LimitReached: return $"Sorular ve yazı yardımı bu ay kapalı, {AssistantDates.On(AiMonth.Current().AddMonths(1))} yeniden açılır.";
            default: return "Şu an cevap veremiyorum. Biraz sonra yeniden dene.";
        }
    }

    // usedToday: kişinin bugün sorduğu soru sayısı
    public static AssistantAskState AskState(CompanyAiState? ai, int usedToday)
    {
        const int maxLength = AskAssistantCommandValidator.MaxTextLength;

        switch (ai?.Status)
        {
            case CompanyAiStatus.Active:
                // Sayı gün içinde düşürüldüyse kullanılan, haktan fazla olabilir
                var quota = new AssistantDailyQuota(ai.DailyQuestionLimit, Math.Max(0, ai.DailyQuestionLimit - usedToday));
                return quota.Left > 0
                    ? new AssistantAskState(true, maxLength, null, null, quota)
                    : new AssistantAskState(false, maxLength, "Bugünkü soru hakkın bitti",
                        "Yarın yeniden sorabilirsin. İznini ve görevlerini düğmelerden görebilirsin.", quota);
            case CompanyAiStatus.LimitReached:
                return new AssistantAskState(false, maxLength, "Sorular ve yazı yardımı bu ay kapalı", $"{AssistantDates.On(ai.RenewsOn)} yeniden açılır.", null);
            default:
                return new AssistantAskState(false, maxLength, "Şirketinde yapay zekâ özellikleri kapalı",
                    "Soru sorulamaz, yazı yardımı kullanılamaz. Hatırlatmalar gelmeye devam eder, aşağıdaki bilgilere bakabilirsin.", null);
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