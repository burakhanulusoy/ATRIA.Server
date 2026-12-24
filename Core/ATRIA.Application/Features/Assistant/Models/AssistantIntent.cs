using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.Assistant.Models;

// Yazılan mesaj ne istiyor? Yapay zekâ önce sadece bunu seçer.
// Adları talimatta (AssistantPrompts.Reading) geçer: değiştirirsen orada da değiştir.
[JsonConverter(typeof(JsonStringEnumConverter<AssistantIntent>))]
public enum AssistantIntent
{
    Meetings = 1,             // Toplantılarda konuşulan, karara bağlanan ya da görev verilen konu
    MeetingDecisions = 2,     // Bir dönemin bütün kararları: "Bu hafta ne karar alındı?"
    OpenIssues = 3,           // Bir dönemin açık kalan konuları
    LastMeeting = 4,          // "Son toplantıda ne konuşuldu?"
    MeetingWriting = 5,       // Toplantıdan yazı: "Son kararları e-posta yap"
    MeetingPreparation = 6,   // "Beni giriş ekranı toplantısına hazırla"
    MeetingAgenda = 7,        // "Sprint Planlama için gündem hazırla"
    WritingHelp = 8,          // Düzeltme, kısaltma, çeviri, özetleme, taslak
    MyLeaveBalance = 9,
    MyTasks = 10,
    OnLeaveToday = 11,
    OthersRecords = 12,       // Başkasının izni, raporu, dosyası, mesajı
    PersonOpinion = 13,       // Bir kişiyi değerlendirme
    Help = 14,                // "Neler yapabilirsin?"
    Greeting = 15,
    Thanks = 16,
    Unclear = 17,             // Toplantı isteği ama konusu belli değil
    OutOfScope = 18           // Genel bilgi, haber, kod, işlem yaptırma
}

// Search: toplantılarda aranacak kısa ifade; Meetings, MeetingWriting, MeetingPreparation ve MeetingAgenda'da dolu.
// Question: sorunun tek başına anlaşılan hâli ("Kim yapacak?" → "Giriş ekranını kim yapacak?").
// From, To: MeetingDecisions ve OpenIssues'ta dönem (yyyy-AA-gg); dönem söylenmediyse boş.
public record AssistantReading(AssistantIntent Intent, string Search, string Question, string From, string To);