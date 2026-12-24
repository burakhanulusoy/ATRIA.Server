using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Results;

// Not almanın durumu, BAKAN KİŞİYE göre
public record MeetingNotesResult(
    bool IsVisible,                    // false: gizli toplantı ya da yapay zekâsı kapalı şirket; not almayla ilgili hiçbir şey gösterilmez
    bool IsActive,                     // "Not alınıyor"
    DateTime? StartedAt,               // UTC; "18 dakikadır açık"
    MeetingNoteStopReason? StopReason, // Durduysa neden
    MeetingNoteDecision? MyDecision,   // Boşsa henüz cevaplamadı
    bool ShouldAsk,                    // true: "Konuşman notlara girsin mi?" penceresini aç
    MeetingNotesOwnerView? Owner,      // Sadece toplantının yöneticisinde
    MeetingNotesNoticeResult Notice);

public record MeetingNotesOwnerView(
    bool CanStart,
    string? UnavailableText,           // Doluysa düğmenin yerinde bu yazı: şirketin aylık hakkı doldu
    DateTime? AnswerBy,                // Doluysa "Not alma devam etsin mi?" soruldu; bu saate (UTC) kadar cevap bekleniyor
    int? AcceptedCount,                // "4 kişiden 3'ü kabul etti". Odada az kişi varken ikisi de boş.
    int? PeopleCount);

// Hem başlatma penceresinde hem onay sorusunda görünen yazı. Cevapla birlikte Version geri gönderilir.
public record MeetingNotesNoticeResult(int Version, IReadOnlyList<string> Items);