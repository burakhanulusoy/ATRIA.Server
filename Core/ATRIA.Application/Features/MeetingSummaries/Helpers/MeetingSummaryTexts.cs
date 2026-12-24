using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingSummaries.Helpers;

// Özetin sabit metinleri (onaylı MeetingSummary ve MeetingSummaryStates tasarımları)
public static class MeetingSummaryTexts
{
    public static string? ForStatus(MeetingSummaryStatus status)
    {
        switch (status)
        {
            case MeetingSummaryStatus.Preparing: return "Toplantı özeti hazırlanıyor";
            case MeetingSummaryStatus.NotEnoughSpeech: return "Özet için yeterli konuşma yok";
            case MeetingSummaryStatus.Failed: return "Özet çıkarılamadı";
            default: return null;
        }
    }

    public static string ForWarning(MeetingSummaryWarning warning)
    {
        switch (warning)
        {
            case MeetingSummaryWarning.UnclearSpeech: return "Sesin bir kısmı net duyulmadı, özet eksik olabilir.";
            case MeetingSummaryWarning.MissingSpeech: return "Toplantının bir kısmı yazıya çevrilemedi, özet eksik olabilir.";
            case MeetingSummaryWarning.UnrecordedPeople: return "Bazı katılımcıların konuşması özete dahil değil.";
            default: return "Özet eksik olabilir.";
        }
    }
}