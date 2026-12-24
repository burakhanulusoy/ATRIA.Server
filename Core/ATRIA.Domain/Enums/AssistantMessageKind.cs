namespace ATRIA.Domain.Enums;

// Atria Asistan sohbetindeki mesajın türü. Angular karta göre çizer; Question kişinin kendi balonudur.
public enum AssistantMessageKind
{
    Question = 1,               // Kişinin sorusu: hazır düğme ya da yazdığı metin
    Answer = 2,
    TaskAwaitingApproval = 3,   // Onaylayıcıya: "Ahmet Yılmaz 2 görevi bitirdi"
    TaskReturned = 4,           // Kişiye: görevi geri gönderildi
    MeetingTasksCancelled = 5,  // Toplantı yöneticisine: toplantı kendiliğinden kapandı, görevler iptal oldu
    AiLimitWarning = 6,         // Müdüre: yapay zekâ hakkının %80'i kullanıldı
    AiLimitReached = 7,         // Müdüre: hak doldu
    AiExtraGranted = 8,         // Müdüre: ek hak açıldı
    MorningSummary = 9,         // Mesai başında: görevler, onaylar, (İK) biten belgeler
    MeetingSummary = 10,        // Toplantıya katılana: özet ve kendi görevleri
    MeetingSummaryFailed = 11,  // Toplantı yöneticisine: özet çıkarılamadı
    MeetingSummaryShared = 12   // Davet edilip gelmeyene: yönetici özeti paylaştı
}