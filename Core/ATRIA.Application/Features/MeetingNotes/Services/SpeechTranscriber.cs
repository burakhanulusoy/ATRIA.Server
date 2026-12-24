using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Helpers;

namespace ATRIA.Application.Features.MeetingNotes.Services;

// Konuşma parçasını yazıya çevirir. Model yazdığından emin değilse aynı ses bir kez daha çevrilir, emin olunan kalır.
// İkisinde de emin değilse ya da ses bozuksa parça "net duyulmadı" sayılır ve özete girmez.
public class SpeechTranscriber(AiClient aiClient)
{
    // Az örnekle seçildi (24 Aralık 2026): gerçek toplantılarda yeniden bakılacak
    private const double MinConfidence = 0.88;

    public async Task<AiAnswer<SpeechText>> TranscribeAsync(
        Guid companyId, byte[] wav, string topic, IReadOnlyList<string> participantNames)
    {
        var request = new AiTranscriptionRequest(wav, topic, participantNames, WithConfidence: true);

        AiAnswer<AiTranscript> first = await aiClient.TranscribeAsync(companyId, request, finishStartedWork: true);
        if (!first.Succeeded)
        {
            return new AiAnswer<SpeechText>(null, first.Failure);
        }

        AiTranscript best = first.Value!;
        if (IsUnsure(best))
        {
            // İkinci deneme olmazsa ilkiyle devam edilir
            AiAnswer<AiTranscript> second = await aiClient.TranscribeAsync(companyId, request, finishStartedWork: true);
            if (second.Value?.Confidence > best.Confidence)
            {
                best = second.Value;
            }
        }

        return new AiAnswer<SpeechText>(new SpeechText(best.Text, IsUnsure(best) || SoundQualityMeter.Measure(wav).IsPoor), null);
    }

    // Model güven bilgisi vermediyse (Confidence boş) sadece sesin kendisine bakılır
    private static bool IsUnsure(AiTranscript transcript)
    {
        return transcript.Text.Length > 0 && transcript.Confidence < MinConfidence;
    }
}

public record SpeechText(string Text, bool IsUnclear);