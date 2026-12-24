namespace ATRIA.Domain.Enums;

// Bir konuşma parçasının yazıya çevrilme durumu
public enum MeetingNotePartStatus
{
    Processing = 1,   // Yazıya çevriliyor
    Finished = 2,
    Waiting = 3       // Yapay zekâ cevap vermedi, tarayıcı yeniden gönderecek. Böyle kalırsa özet eksiktir.
}