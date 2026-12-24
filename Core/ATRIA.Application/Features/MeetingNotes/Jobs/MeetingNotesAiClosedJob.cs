using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MeetingNotes.Helpers;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.MeetingNotes.Jobs;

// Müdür yapay zekâyı kapattı ya da uygulama sahibi durdurdu: yapay zekâsı kapalı şirketlerde süren not almalar durur.
// Neden kuyrukta? Uygulama sahibinin isteğinde şirket kapsamı açılamaz; her toplantı kendi şirketinin kapsamında işlenir.
public class MeetingNotesAiClosedJob(
    IMeetingNoteStore store,
    CompanyAiAccess aiAccess,
    IServiceScopeFactory scopeFactory,
    ILogger<MeetingNotesAiClosedJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        foreach (LiveMeetingRef meetingRef in await store.GetActiveMeetingsAsync(cancellationToken))
        {
            // Bir toplantıdaki hata diğerlerini durdurmasın
            try
            {
                if (MeetingNotesPolicy.IsAiOpen(await aiAccess.GetAsync(meetingRef.CompanyId, cancellationToken)))
                {
                    continue;
                }

                await scopeFactory.RunForCompanyAsync(meetingRef.CompanyId, async services =>
                {
                    Meeting? meeting = await services.GetRequiredService<IRepository<Meeting>>()
                        .GetByIdAsync(meetingRef.MeetingId, m => m.Participants);
                    if (meeting is not null)
                    {
                        await services.GetRequiredService<MeetingNotesControl>()
                            .StopAsync(meeting, MeetingNoteStopReason.AiClosed, cancellationToken);
                    }
                });
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Yapay zekâ kapandı ama not alma durdurulamadı. Toplantı: {MeetingId}", meetingRef.MeetingId);
            }
        }
    }
}