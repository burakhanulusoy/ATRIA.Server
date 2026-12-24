using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.MeetingNotes.Results;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.MeetingNotes.Helpers;

// Not almanın metinleri (onaylı MeetingConsent ve MeetingNotesStates tasarımları)
public static class MeetingNotesTexts
{
    public const string SecretMeeting = "Gizli toplantıda not alınmaz.";
    public const string AiClosed = "Şirketinizde yapay zekâ kapalı olduğu için not alınamıyor.";
    public const string NotActive = "Not alma açık değil.";
    public const string NeverStarted = "Bu toplantıda not alma başlatılmadı.";
    public const string NoticeChanged = "Bu yazı güncellendi. Sayfayı yenileyip yeni hâlini okuyun.";

    public const string UnreadableAudio = "Ses parçası beklenen biçimde değil.";

    public static string LimitReached(DateOnly renewsOn)
    {
        return $"Not alma bu ay kullanılamıyor. Yapay zekâ hakkı {AssistantDates.On(renewsOn)} yenilenir.";
    }

    // Kişinin kabul ettiği yazı. Değiştirirsen MeetingNotesNotice.CurrentVersion'ı da artır.
    public static MeetingNotesNoticeResult Notice()
    {
        return new MeetingNotesNoticeResult(
            MeetingNotesNotice.CurrentVersion,
            [
                "Sadece konuştuğun anlar yazıya çevrilir, ses kaydı saklanmaz.",
                "Yazıya çevirme yurt dışındaki bir yapay zekâ servisinde (OpenAI) yapılır.",
                "Yazı, toplantı özeti çıkınca silinir.",
                "Toplantı sürerken istediğin an vazgeçebilirsin. O ana kadar söylediklerin özette kalır.",
                "Kulaklık tak. Aynı odadaki kişilerin sesi de mikrofonuna girebilir."
            ]);
    }
}