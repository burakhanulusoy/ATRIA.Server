namespace ATRIA.Application.Contracts.Infrastructure;

// Toplantının ileri tarihli işleri (Hangfire'ın gecikmeli işi). Application Hangfire'ı TANIMAZ, bu arayüzü bilir;
// uygulaması Infrastructure'da (HangfireMeetingJobScheduler). İş PostgreSQL'de saklanır: API yeniden başlasa kaybolmaz.
public interface IMeetingJobScheduler
{
    // Yöneticinin bağlantısı koptu: "delay" sonra hâlâ dönmemişse yöneticilik sıradakine geçer (MeetingOwnerReturnJob).
    // leftAt: bu kopuşun anı. Yönetici dönüp tekrar koparsa eski iş bunu fark eder ve bir şey yapmaz.
    void ScheduleOwnerReturnCheck(Guid companyId, Guid meetingId, Guid ownerId, DateTime leftAt, TimeSpan delay);
}