using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingSummaries.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Models;
using ATRIA.Domain.Enums;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Konuşma metninden özet çıkarır. Uydurma karar yazılmasın diye üç aşamalıdır:
//   1) Yapay zekâ kararları, konuları ve açık kalanları DAYANDIĞI SATIR NUMARALARIYLA çıkarır.
//   2) Kod kontrol eder: satır gerçekten var mı, kararda adı geçen kişi o satırlarda geçiyor mu? Dayanağı olmayan atılır.
//   3) Yapay zekâ her kararı kendi satırlarıyla karşılaştırır (desteklenmeyen atılır) ve kısa özeti yazar.
public class MeetingSummarizer(AiClient aiClient)
{
    private const int MinWordCount = 40;   // Bundan kısa konuşmadan özet çıkarılmaz: uydurmaya yol açar
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // companyId: masrafı kimin (boş: uygulama sahibinin denemesi). Başlamış iş olduğu için aylık hak dolsa da çalışır.
    public async Task<AiAnswer<MeetingSummaryDraft>> SummarizeAsync(
        Guid? companyId, MeetingTranscript transcript, CancellationToken cancellationToken = default)
    {
        if (transcript.Lines.Sum(l => Words(l.Text).Count()) < MinWordCount)
        {
            return new AiAnswer<MeetingSummaryDraft>(MeetingSummaryDraft.Empty, null);
        }

        // 1) Maddeleri dayandıkları satırlarla çıkar
        AiAnswer<Extraction> extraction = await aiClient.GenerateAsync<Extraction>(AiJob.Summary, companyId,
            new AiGenerationRequest(MeetingSummaryPrompts.Extraction, MeetingSummaryPrompts.WriteTranscript(transcript), "meeting_items", ExtractionSchema()),
            finishStartedWork: true, cancellationToken);
        if (!extraction.Succeeded)
        {
            return new AiAnswer<MeetingSummaryDraft>(null, extraction.Failure);
        }

        // 2) Dayanağı olmayan maddeler elenir
        List<(string Text, IReadOnlyList<SpokenLine> Evidence)> decisions = WithEvidence(extraction.Value!.Decisions, transcript)
            .Where(d => ArePeopleSupported(d.Text, d.Evidence, transcript.Participants))
            .ToList();
        List<string> topics = WithEvidence(extraction.Value.Topics, transcript).Select(t => t.Text).ToList();
        List<string> openIssues = WithEvidence(extraction.Value.OpenIssues, transcript).Select(i => i.Text).ToList();

        if (decisions.Count + topics.Count + openIssues.Count == 0)
        {
            return new AiAnswer<MeetingSummaryDraft>(MeetingSummaryDraft.Empty, null);
        }

        // 3) Kararları satırlarıyla karşılaştır, kısa özeti yaz
        AiAnswer<Review> review = await aiClient.GenerateAsync<Review>(AiJob.Summary, companyId,
            new AiGenerationRequest(MeetingSummaryPrompts.Review,
                MeetingSummaryPrompts.WriteDraft(transcript.Title, decisions, topics, openIssues), "meeting_review", ReviewSchema()),
            finishStartedWork: true, cancellationToken);
        if (!review.Succeeded)
        {
            return new AiAnswer<MeetingSummaryDraft>(null, review.Failure);
        }

        List<string> supported = decisions
            .Where((_, index) => !review.Value!.UnsupportedDecisions.Contains(index + 1))
            .Select(d => d.Text)
            .ToList();

        // Kısa özet boş geldiyse cevap işe yaramaz: yeniden denensin
        string overview = review.Value!.Summary.Trim();
        return overview.Length == 0
            ? new AiAnswer<MeetingSummaryDraft>(null, AiFailureKind.UnreadableAnswer)
            : new AiAnswer<MeetingSummaryDraft>(new MeetingSummaryDraft(overview, supported, topics, openIssues), null);
    }

    // Gösterdiği satırlardan en az biri gerçekten olan maddeler
    private static List<(string Text, IReadOnlyList<SpokenLine> Evidence)> WithEvidence(IEnumerable<Item> items, MeetingTranscript transcript)
    {
        var found = new List<(string Text, IReadOnlyList<SpokenLine> Evidence)>();

        foreach (Item item in items.Where(i => !string.IsNullOrWhiteSpace(i.Text)))
        {
            List<SpokenLine> evidence = item.Lines
                .Where(n => n >= 1 && n <= transcript.Lines.Count)
                .Distinct()
                .Order()
                .Select(n => transcript.Lines[n - 1])
                .ToList();

            if (evidence.Count > 0)
            {
                found.Add((item.Text.Trim(), evidence));
            }
        }

        return found;
    }

    // Kararda adı geçen her katılımcı, dayandığı satırlarda ya konuşmuş ya da anılmış olmalı ("Mert yazacak" gibi).
    // Aynı ada sahip iki kişi varsa ikisinden biri yeter.
    private static bool ArePeopleSupported(string decision, IReadOnlyList<SpokenLine> evidence, IReadOnlyList<string> participants)
    {
        HashSet<string> decisionWords = Words(decision).ToHashSet();

        return participants
            .Select(FirstName)
            .Where(decisionWords.Contains)
            .All(name => evidence.Any(line =>
                FirstName(line.Speaker) == name || Words(line.Text).Any(w => w.StartsWith(name, ignoreCase: true, Turkish))));
    }

    private static string FirstName(string fullName)
    {
        return fullName.Split(' ')[0];
    }

    private static IEnumerable<string> Words(string text)
    {
        return Regex.Matches(text, @"[\p{L}\p{N}]+").Select(m => m.Value);
    }


    // ---------- YAPAY ZEKÂNIN CEVAP BİÇİMİ (alan adları şemayla aynı olmalı) ----------

    private record Extraction(List<Item> Decisions, List<Item> Topics, List<Item> OpenIssues);
    private record Item(string Text, List<int> Lines);
    private record Review(string Summary, List<int> UnsupportedDecisions);

    private static JsonObject ExtractionSchema()
    {
        return AiSchema.ObjectOf(("decisions", ItemList()), ("topics", ItemList()), ("openIssues", ItemList()));
    }

    private static JsonObject ItemList()
    {
        return AiSchema.ListOf(AiSchema.ObjectOf(("text", AiSchema.Text()), ("lines", AiSchema.ListOf(AiSchema.Integer()))));
    }

    private static JsonObject ReviewSchema()
    {
        return AiSchema.ObjectOf(("summary", AiSchema.Text()), ("unsupportedDecisions", AiSchema.ListOf(AiSchema.Integer())));
    }
}