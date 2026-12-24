using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.Assistant.Models;

// Yazılan mesaj ne istiyor? Yapay zekâ sadece bunu seçer; toplantı dışındaki cevapların hepsini kod yazar.
// Adları talimatta (AssistantPrompts.Reading) geçer: değiştirirsen orada da değiştir.
[JsonConverter(typeof(JsonStringEnumConverter<AssistantIntent>))]
public enum AssistantIntent
{
    Meetings = 1,          // Toplantılarda konuşulan, karara bağlanan ya da görev verilen konu
    MyLeaveBalance = 2,
    MyTasks = 3,
    OnLeaveToday = 4,
    OthersRecords = 5,     // Başkasının izni, raporu, dosyası, mesajı
    PersonOpinion = 6,     // Bir kişiyi değerlendirme
    Greeting = 7,
    Thanks = 8,
    Unclear = 9,           // Toplantı sorusu ama konusu belli değil
    OutOfScope = 10        // Genel bilgi, haber, kod, işlem yaptırma
}

// Search: sadece Meetings'te dolu, toplantılarda aranacak kısa ifade
public record AssistantReading(AssistantIntent Intent, string Search);