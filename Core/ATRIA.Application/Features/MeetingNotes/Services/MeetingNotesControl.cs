using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.MeetingNotes.Services;

// Not almanın başladığı, sürdüğü ve durduğu TEK yer. Yetki kontrolü burada yok, handler'lar yapar.
// meeting: katılımcılarıyla birlikte yüklenmiş olmalı (bildirimler içeridekilere gider).
public class MeetingNotesControl(
    IRepository<MeetingNoteSession> sessionRepository,
        IRepository<MeetingSummary> summaryRepository,
    IMeetingNoteStore store,
    MeetingNoteConsents consents,
    IMeetingNotesScheduler scheduler,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork,
    ILogger<MeetingNotesControl> logger)
{
    // Takip edilir: değişiklik yapılıp kaydedilebilir
    public async Task<MeetingNoteSession?> FindAsync(Guid meetingId)
    {
        return await sessionRepository.GetFirstAsync(s => s.MeetingId == meetingId);
    }

    // Başlatan yöneticiye ayrıca sorulmaz: başlatma penceresindeki yazıyla kendi sesi için de kabul etmiş olur
    public async Task StartAsync(Meeting meeting, MeetingNoteSession? session, Guid startedById, CancellationToken cancellationToken)
    {
        if (session is null)
        {
            session = new MeetingNoteSession { CompanyId = meeting.CompanyId, MeetingId = meeting.Id };
            sessionRepository.Add(session);
        }

        session.IsActive = true;
        session.StartedAt = DateTime.UtcNow;
        session.StoppedAt = null;
        session.StopReason = null;
        session.ContinueAskedAt = null;
        session.Round++;

        if ((await consents.GetCurrentAsync(meeting.Id)).GetValueOrDefault(startedById) != MeetingNoteDecision.Accepted)
        {
            consents.Record(meeting, startedById, MeetingNoteDecision.Accepted);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        scheduler.ScheduleContinueQuestion(meeting.CompanyId, meeting.Id, session.Round);
        await notifications.NotesChangedAsync(meeting);
    }

    // Durdurulmuşsa hiçbir şey yapmaz (çift tıklama, geç kalan iş)
    public async Task StopAsync(Meeting meeting, MeetingNoteStopReason reason, CancellationToken cancellationToken)
    {
        MeetingNoteSession? session = await FindAsync(meeting.Id);
        if (session?.IsActive != true)
        {
            return;
        }

        MarkStopped(session, reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.NotesChangedAsync(meeting);
    }

    // 2 saat doldu: yöneticiye sorulur
    public async Task AskToContinueAsync(Meeting meeting, MeetingNoteSession session, CancellationToken cancellationToken)
    {
        session.ContinueAskedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        scheduler.ScheduleStopIfNoAnswer(meeting.CompanyId, meeting.Id, session.Round);
        await notifications.NotesChangedAsync(meeting, [meeting.OwnerId]);
    }

    // "Devam et": 2 saat baştan sayılır
    public async Task ContinueAsync(Meeting meeting, MeetingNoteSession session, CancellationToken cancellationToken)
    {
        session.ContinueAskedAt = null;
        session.Round++;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        scheduler.ScheduleContinueQuestion(meeting.CompanyId, meeting.Id, session.Round);
        await notifications.NotesChangedAsync(meeting, [meeting.OwnerId]);
    }

    // Toplantı bitti (MeetingCloser): not alma kapanır, not alındıysa özet hazırlanmaya başlar.
    // Toplantı o an kaydedilmiştir: hata olursa loga yazılır, bitiş geri alınmaz.
    // Kalan "İstemiyorum" cevaplarını gece işi de siler.
    public async Task CloseAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        try
        {
            MeetingNoteSession? session = await FindAsync(meeting.Id);
            if (session is null)
            {
                return;
            }

            if (session.IsActive)
            {
                MarkStopped(session, MeetingNoteStopReason.MeetingEnded);
            }

            summaryRepository.Add(new MeetingSummary
            {
                CompanyId = meeting.CompanyId,
                MeetingId = meeting.Id,
                Status = MeetingSummaryStatus.Preparing
            });
            await unitOfWork.SaveChangesAsync(cancellationToken);
            scheduler.ScheduleSummary(meeting.CompanyId, meeting.Id, attempt: 1, MeetingNotesLimits.SummaryDelay);

            await store.DeleteDeclinedAsync(meeting.Id, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Biten toplantının not alması kapatılamadı. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    private static void MarkStopped(MeetingNoteSession session, MeetingNoteStopReason reason)
    {
        session.IsActive = false;
        session.StoppedAt = DateTime.UtcNow;
        session.StopReason = reason;
        session.ContinueAskedAt = null;
    }
}