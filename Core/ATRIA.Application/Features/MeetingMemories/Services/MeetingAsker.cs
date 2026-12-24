using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingMemories.Models;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Toplantılardan cevaplanan her isteğin ortak yolu: kişinin görebildiği en yakın toplantıları bulur, yapay zekâya onlarla sorar.
public class MeetingAsker(MeetingMemorySearch memorySearch, AiClient aiClient)
{
    // T: yapay zekânın cevap biçimi, schema ile aynı alanlar
    public async Task<AiAnswer<MeetingReply<T>>> AskAsync<T>(
        MeetingRequest request, string instructions, string schemaName, JsonObject schema, CancellationToken cancellationToken)
        where T : class
    {
        AiAnswer<IReadOnlyList<RememberedMeeting>> found = await memorySearch.FindAsync(request.Search, cancellationToken);
        if (!found.Succeeded)
        {
            return new AiAnswer<MeetingReply<T>>(null, found.Failure);
        }

        IReadOnlyList<RememberedMeeting> meetings = found.Value!;
        if (meetings.Count == 0)
        {
            return new AiAnswer<MeetingReply<T>>(new MeetingReply<T>(null, meetings), null);
        }

        AiAnswer<T> answer = await aiClient.GenerateAsync<T>(AiJob.Assistant, request.Asker.CompanyId,
            new AiGenerationRequest(instructions, MeetingMemoryPrompts.WriteRequest(request, meetings), schemaName, schema),
            cancellationToken: cancellationToken);

        return answer.Succeeded
            ? new AiAnswer<MeetingReply<T>>(new MeetingReply<T>(answer.Value, meetings), null)
            : new AiAnswer<MeetingReply<T>>(null, answer.Failure);
    }
}