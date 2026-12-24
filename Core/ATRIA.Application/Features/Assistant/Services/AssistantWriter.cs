using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.Assistant.Services;

// Yazı yardımı: düzeltme, kısaltma, resmî ya da samimi yapma, çeviri, özetleme, kişinin verdiği bilgiyle taslak.
// Yazıyı Asistan göndermez, kişi kopyalar. Toplantıdan yazı hazırlama MeetingTextWriter'da.
public class AssistantWriter(AiClient aiClient)
{
    // text ve previous: numaraları gizlenmiş hâlleri; numbers onları cevapta geri koyar
    public async Task<AiAnswer<AssistantContent>> WriteAsync(
        string text, IReadOnlyList<AssistantExchange> previous, SensitiveNumbers numbers, AppUser user, CancellationToken cancellationToken)
    {
        AiAnswer<Reply> answer = await aiClient.GenerateAsync<Reply>(AiJob.Assistant, user.CompanyId,
            new AiGenerationRequest(AssistantPrompts.Writing,
                AssistantPrompts.WriteWritingRequest(text, user.FullName, previous), "writing_help", ReplySchema()),
            cancellationToken: cancellationToken);
        if (!answer.Succeeded)
        {
            return new AiAnswer<AssistantContent>(null, answer.Failure);
        }

        return new AiAnswer<AssistantContent>(Build(answer.Value!, numbers), null);
    }

    private static AssistantContent Build(Reply reply, SensitiveNumbers numbers)
    {
        if (reply.Kind == AssistantWritingKind.NotAllowed)
        {
            return AssistantTexts.OutOfScope();
        }

        return reply.Kind == AssistantWritingKind.MissingText || string.IsNullOrWhiteSpace(reply.Text)
            ? AssistantTexts.WritingIsMissing()
            : AssistantDrafts.Create(reply.Kind, reply.Text, numbers);
    }

    // ---------- YAPAY ZEKÂNIN CEVAP BİÇİMİ (alan adları şemayla aynı olmalı) ----------

    private record Reply(AssistantWritingKind Kind, string Text);

    private static JsonObject ReplySchema()
    {
        return AiSchema.ObjectOf(("kind", AiSchema.OneOf<AssistantWritingKind>()), ("text", AiSchema.Text()));
    }
}