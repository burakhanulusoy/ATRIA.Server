namespace ATRIA.Application.Features.MeetingSummaries.Models;

// Özeti çıkarılacak konuşma, söyleniş sırasıyla. Net duyulmayan parçalar buraya hiç girmez.
// TaskTitles: toplantıda verilen görevler; tutanakta zaten yazdıkları için karar olarak tekrarlanmasın diye verilir.
public record MeetingTranscript(
    string Title, IReadOnlyList<string> Participants, IReadOnlyList<string> TaskTitles, IReadOnlyList<SpokenLine> Lines);

public record SpokenLine(string Speaker, DateTime SpokenAt, string Text);