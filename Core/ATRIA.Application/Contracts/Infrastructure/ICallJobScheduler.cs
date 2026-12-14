namespace ATRIA.Application.Contracts.Infrastructure;

// Aramanın ileri tarihli işi (Hangfire'ın gecikmeli işi; uygulaması Infrastructure'da: HangfireCallJobScheduler).
public interface ICallJobScheduler
{
    // "delay" sonra arama hâlâ çalıyorsa cevapsız yazılır (CallRingTimeoutJob). Angular'ın 30 saniye sayacının yedeği.
    void ScheduleRingTimeoutCheck(Guid companyId, Guid callId, TimeSpan delay);
}