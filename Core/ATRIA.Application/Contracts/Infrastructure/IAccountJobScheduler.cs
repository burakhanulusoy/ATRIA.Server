namespace ATRIA.Application.Contracts.Infrastructure;

// Hesap güvenliğinin ileri tarihli işi (Hangfire'ın gecikmeli işi; uygulaması Infrastructure'da: HangfireAccountJobScheduler).
public interface IAccountJobScheduler
{
    // "delay" sonra müdürün bekleyen telefon numarası geçerli olur (PendingPhoneChangeJob)
    void SchedulePendingPhoneChange(Guid userId, TimeSpan delay);
}