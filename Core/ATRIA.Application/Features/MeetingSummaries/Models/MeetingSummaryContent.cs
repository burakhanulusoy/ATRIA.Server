namespace ATRIA.Application.Features.MeetingSummaries.Models;

// Yapay zekânın çıkardığı ve kontrol edilmiş özet. Görevler burada yok: onlar tutanaktan gelir.
public record MeetingSummaryDraft(
    string Overview, IReadOnlyList<string> Decisions, IReadOnlyList<string> Topics, IReadOnlyList<string> OpenIssues)
{
    // Özet çıkaracak kadar konuşma yok
    public static readonly MeetingSummaryDraft Empty = new(string.Empty, [], [], []);

    public bool IsEmpty
    {
        get { return Overview.Length == 0; }
    }
}

// Veritabanında şifreli duran içerik
public record MeetingSummaryContent(
    string Overview,
    IReadOnlyList<string> Decisions,
    IReadOnlyList<string> Topics,
    IReadOnlyList<string> OpenIssues,
    IReadOnlyList<MeetingSummaryWarning> Warnings);

// Özetin altındaki uyarılar
public enum MeetingSummaryWarning
{
    UnclearSpeech = 1,       // Sesi bozuk gelen parçalar özete girmedi
    MissingSpeech = 2,       // Bir kısmı hiç yazıya çevrilemedi
    UnrecordedPeople = 3,    // Kabul etmeyen ya da vazgeçen var (4 ve üzeri kişide)
    MayBeIncomplete = 4      // Aynısı küçük toplantıda: sebep yazılmaz, kimin kabul etmediği belli olurdu
}