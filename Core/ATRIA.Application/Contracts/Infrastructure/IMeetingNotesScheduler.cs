namespace ATRIA.Application.Contracts.Infrastructure;

// Not almanın arka plan işleri (uygulaması Infrastructure'da: HangfireMeetingNotesScheduler)
public interface IMeetingNotesScheduler
{
    // round: MeetingNoteSession.Round. İş çalıştığında numara değiştiyse iş hiçbir şey yapmaz.
    void ScheduleContinueQuestion(Guid companyId, Guid meetingId, int round);
    void ScheduleStopIfNoAnswer(Guid companyId, Guid meetingId, int round);

    // Biten toplantının özeti. attempt: kaçıncı deneme (1'den başlar).
    void ScheduleSummary(Guid companyId, Guid meetingId, int attempt, TimeSpan delay);

    // Yapay zekâ bir şirkette ya da hepsinde kapandı: oralarda süren not almalar hemen durdurulur
    void StopWhereAiIsClosed();
}