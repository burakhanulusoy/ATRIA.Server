using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.Assistant.Models;

// Yazı yardımında ne yapıldı? Yapay zekâ seçer. Adları talimatta (AssistantPrompts.Writing) geçer: değiştirirsen orada da değiştir.
[JsonConverter(typeof(JsonStringEnumConverter<AssistantWritingKind>))]
public enum AssistantWritingKind
{
    Corrected = 1,     // Yazı ve imla düzeltme
    Rewritten = 2,     // Kısaltma, resmî ya da samimi yapma
    Translated = 3,
    Summarized = 4,    // Uzun yazıyı özetleme, maddeleme
    Drafted = 5,       // E-posta, mesaj ya da duyuru taslağı
    MissingText = 6,   // Üzerinde çalışılacak yazı yok
    NotAllowed = 7     // Genel bilgi, ödev, kod, tavsiye, kişi değerlendirme
}