using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.Assistant.Models;

// Yazılan mesaj ne istiyor? Yapay zekâ sadece bunu seçer; Meetings dışındaki cevapların hepsini kod yazar.
// Adları talimatta (AssistantPrompts.Reading) geçer: değiştirirsen orada da değiştir.
[JsonConverter(typeof(JsonStringEnumConverter<AssistantIntent>))]
public enum AssistantIntent
{
    Meetings = 1,          // Toplantılarda konuşulan, karara bağlanan ya da görev verilen konu
    MeetingDecisions = 2,  // Bir dönemin bütün kararları: "Bu hafta ne karar alındı?"
    OpenIssues = 3,        // Bir dönemin açık kalan konuları
    LastMeeting = 4,       // "Son toplantıda ne konuşuldu?"
    MyLeaveBalance = 5,
    MyTasks = 6,
    OnLeaveToday = 7,
    OthersRecords = 8,     // Başkasının izni, raporu, dosyası, mesajı
    PersonOpinion = 9,     // Bir kişiyi değerlendirme
    Greeting = 10,
    Thanks = 11,
    Unclear = 12,          // Toplantı sorusu ama konusu belli değil
    OutOfScope = 13        // Genel bilgi, haber, kod, işlem yaptırma
}

// Search: sadece Meetings'te dolu, toplantılarda aranacak kısa ifade.
// Question: sorunun tek başına anlaşılan hâli ("Kim yapacak?" → "Giriş ekranını kim yapacak?").
// From, To: MeetingDecisions ve OpenIssues'ta dönem (yyyy-AA-gg); dönem söylenmediyse boş.
public record AssistantReading(AssistantIntent Intent, string Search, string Question, string From, string To);