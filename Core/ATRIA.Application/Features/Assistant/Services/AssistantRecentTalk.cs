using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Assistant.Services;

// "Peki bunu kim yapacak?", "Daha kısa yap" anlaşılsın diye son birkaç soru ve cevap. Yapay zekâya SADECE toplantı ve
// yazı yardımı cevapları gider: izin ve görev cevapları UseInFollowUp işaretli değildir, burada atlanır.
public class AssistantRecentTalk(IAssistantMessageStore store, AssistantMessageCodec codec)
{
    private const int MaxExchanges = 3;
    private const int LookBack = 20;   // Araya giren hatırlatmalarla birlikte bakılacak mesaj
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    // Eskiden yeniye. numbers: kimlik, kart ve IBAN numaraları iki tarafta da gizlenir (hazırlanan yazıda geri konmuş olabilir)
    public async Task<IReadOnlyList<AssistantExchange>> GetAsync(Guid userId, SensitiveNumbers numbers, CancellationToken cancellationToken)
    {
        DateTime since = DateTime.UtcNow - MaxAge;
        List<AssistantMessage> messages = await store.GetPageAsync(userId, beforeSequence: null, LookBack, cancellationToken);

        var exchanges = new List<AssistantExchange>();
        string? question = null;

        foreach (AssistantMessage message in messages.Where(m => m.CreatedAt >= since))
        {
            if (message.Kind == AssistantMessageKind.Question)
            {
                question = codec.Read(message).Title;
            }
            else if (message.Kind == AssistantMessageKind.Answer && question is not null)
            {
                AssistantContent answer = codec.Read(message);
                if (answer.UseInFollowUp)
                {
                    exchanges.Add(new AssistantExchange(question, WriteAnswer(answer)));
                }

                question = null;
            }
        }

        return exchanges
            .TakeLast(MaxExchanges)
            .Select(e => new AssistantExchange(numbers.Hide(e.Question), numbers.Hide(e.Answer)))
            .ToList();
    }

    private static string WriteAnswer(AssistantContent answer)
    {
        IEnumerable<string?> parts =
        [
            answer.Title,
            answer.Text,
            answer.Draft,
            .. (answer.Lines ?? []).Select(l => l.Label is null ? l.Text : $"{l.Label}: {l.Text}")
        ];

        return string.Join(" | ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}