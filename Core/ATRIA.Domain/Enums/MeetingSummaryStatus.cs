namespace ATRIA.Domain.Enums;

public enum MeetingSummaryStatus
{
    Preparing = 1,
    Ready = 2,
    NotEnoughSpeech = 3,   // Çok kısa toplantı ya da toplantıyla ilgili bir şey konuşulmadı
    Failed = 4             // Yapay zekâ denemelerin hiçbirinde cevap vermedi
}