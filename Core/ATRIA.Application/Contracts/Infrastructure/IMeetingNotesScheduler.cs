namespace ATRIA.Application.Contracts.Infrastructure;

// Not almanın arka plan işleri (uygulaması Infrastructure'da: HangfireMeetingNotesScheduler)
public interface IMeetingNotesScheduler
{
    // round: MeetingNoteSession.Round. İş çalıştığında numara değiştiyse iş hiçbir şey yapmaz.
    void ScheduleContinueQuestion(Guid companyId, Guid meetingId, int round);
    void ScheduleStopIfNoAnswer(Guid companyId, Guid meetingId, int round);

    // Yapay zekâ bir şirkette ya da hepsinde kapandı: oralarda süren not almalar hemen durdurulur
    void StopWhereAiIsClosed();
}