namespace ATRIA.Domain.Enums;

public enum MeetingNoteStopReason
{
    StoppedByOwner = 1,
    NoAnswer = 2,       // "Not alma devam etsin mi?" sorusuna 5 dakika cevap gelmedi
    AiClosed = 3,       // Şirketin yapay zekâsı kapatıldı ya da durduruldu
    MeetingEnded = 4
}