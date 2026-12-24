namespace ATRIA.Application.Features.Assistant.Models;

// Bir Asistan mesajının içeriği. Metinleri backend yazar, Angular sadece çizer. Veritabanında şifreli JSON olarak durur.
public record AssistantContent(
    string Title,
    string? Text = null,
    IReadOnlyList<AssistantLine>? Lines = null,
    AssistantAction? Action = null,
    IReadOnlyList<AssistantAction>? Sources = null,      // Cevabın dayandığı toplantılar
    AssistantSuggestion? Suggestion = null,
    bool CanRate = false,          // Altında 👍 ve 👎 görünür
    bool UseInFollowUp = false,    // Peş peşe soruda yapay zekâya gidebilir. İzin ve görev cevaplarında HEP false.
    string? Draft = null,          // Hazırlanan yazı: "Kopyala" düğmesi bunu kopyalar
    string? Note = null);          // En altta küçük yazı: "IBAN yapay zekâya gönderilmedi..."




// Cevabın altında önerilen hazır soru
public record AssistantSuggestion(AssistantQuestion Question, string Label);

// Label: soldaki küçük başlık ("Gecikti", "Yıllık hak"). TaskId doluysa satıra tıklayınca görev açılır.
public record AssistantLine(string Text, string? Label = null, Guid? TaskId = null);

// Mesajın düğmesi. TargetId: açılacak görev ya da toplantı.
public record AssistantAction(AssistantActionKind Kind, string Label, Guid? TargetId = null);

public enum AssistantActionKind
{
    OpenMyLeaves = 1,
    OpenMyTasks = 2,
    OpenTask = 3,
    OpenTaskApprovals = 4,
    OpenMeetingMinutes = 5,
    RequestAiExtra = 6,
    OpenLeaveApprovals = 7,
    OpenPeople = 8,
    OpenMeetingSummary = 9,  // Sadece özet: tutanağı göremeyen kişi (GET /api/meetings/{targetId}/summary)
    OpenAssistantHelp = 10   // "Neler yapabilirim?" penceresi (GET /api/assistant/help)
}

// Hazır düğmeler
public enum AssistantQuestion
{
    LeaveBalance = 1,   // "Kaç gün iznim kaldı?"
    WeekTasks = 2,      // "Bu hafta görevlerim ne?"
    OnLeaveToday = 3,   // "Bugün kim izinli?"
    LastMeeting = 4     // "Son toplantıda ne konuşuldu?"
}