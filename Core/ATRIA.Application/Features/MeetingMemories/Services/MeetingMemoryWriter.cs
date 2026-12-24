using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingMemories.Helpers;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingMemories.Services;

// Bir toplantının özetini aranabilir hâle getirir. Şirketin kapsamında çalışır (MeetingMemoryJob açar).
public class MeetingMemoryWriter(
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingSummary> summaryRepository,
    IRepository<MeetingMemory> memoryRepository,
    IMeetingReadService meetingReadService,
    MeetingSummaryCodec codec,
    AiClient aiClient,
    AiConfiguration configuration,
    IMessageEncryptor encryptor,
    IUnitOfWork unitOfWork)
{
    // false: yapay zekâ cevap vermedi ya da bu şirkette kapalı. Saatlik iş yeniden dener.
    public async Task<bool> WriteAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        // Okumadan ÖNCE alınır: hazırlanırken özet düzeltilirse satır eski sayılsın
        DateTime builtAt = DateTime.UtcNow;

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId);
        MeetingSummary? summary = await summaryRepository.GetFirstAsync(s => s.MeetingId == meetingId && s.Status == MeetingSummaryStatus.Ready);
        if (meeting is null || summary is null)
        {
            return true;
        }

        List<MeetingMinutesTaskRow> tasks = (await meetingReadService.GetMinutesTasksAsync(meetingId, cancellationToken))
            .Where(t => t.ReleasedAt is not null)
            .ToList();
        IReadOnlyList<string> pieces = MeetingMemoryPrompts.WritePieces(
            meeting.Title, codec.Read(summary.Content!, meetingId), tasks);

        AiAnswer<IReadOnlyList<float[]>> vectors = await aiClient.EmbedAsync(meeting.CompanyId, pieces, cancellationToken);
        if (!vectors.Succeeded)
        {
            return false;
        }

        MeetingMemory? memory = await memoryRepository.GetFirstAsync(m => m.MeetingId == meetingId);
        if (memory is null)
        {
            memory = new MeetingMemory { CompanyId = meeting.CompanyId, MeetingId = meetingId };
            memoryRepository.Add(memory);
        }

        memory.Model = await configuration.GetSearchIndexNameAsync();
        memory.Vectors = encryptor.Encrypt(MeetingVectors.Pack(vectors.Value!), meetingId);
        memory.BuiltAt = builtAt;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}