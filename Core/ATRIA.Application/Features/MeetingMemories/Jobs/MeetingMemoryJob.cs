using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingMemories.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.MeetingMemories.Jobs;

// Özetleri aranabilir hâle getiren Hangfire işi
public class MeetingMemoryJob(
    IServiceScopeFactory scopeFactory,
    IMeetingReadService meetingReadService,
    AiConfiguration configuration,
    ILogger<MeetingMemoryJob> logger)
{
    // Özet hazır oldu ya da düzeltildi. Olmazsa saatlik iş tamamlar.
    public async Task RunAsync(Guid companyId, Guid meetingId, CancellationToken cancellationToken)
    {
        await TryWriteAsync(new MeetingToRemember(companyId, meetingId), cancellationToken);
    }

    // Saatte bir ve arama modeli değişince, bütün şirketler: eksik kalan, eskiyen ya da başka modelle hazırlanmış özetler
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<MeetingToRemember> waiting = await meetingReadService.GetMeetingsToRememberAsync(
            await configuration.GetSearchIndexNameAsync(), cancellationToken);
        int written = 0;

        foreach (IGrouping<Guid, MeetingToRemember> company in waiting.GroupBy(m => m.CompanyId))
        {
            foreach (MeetingToRemember meeting in company)
            {
                if (!await TryWriteAsync(meeting, cancellationToken))
                {
                    break;   // Bu şirkette yapay zekâ kapalı ya da cevap vermiyor: gelecek saate
                }

                written++;
            }
        }

        if (written > 0)
        {
            logger.LogInformation("Toplantı hafızası: {Count} özet aranabilir hâle getirildi", written);
        }
    }

    // Her toplantı ayrı kapsamda: birinin hatası diğerlerini durdurmasın
    private async Task<bool> TryWriteAsync(MeetingToRemember meeting, CancellationToken cancellationToken)
    {
        bool isWritten = false;

        try
        {
            await scopeFactory.RunForCompanyAsync(meeting.CompanyId, async services =>
            {
                isWritten = await services.GetRequiredService<MeetingMemoryWriter>().WriteAsync(meeting.MeetingId, cancellationToken);
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Özet aranabilir hâle getirilemedi. Toplantı: {MeetingId}", meeting.MeetingId);
        }

        return isWritten;
    }
}